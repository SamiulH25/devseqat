# Ironfield

A 2.5D (2D sprites in a 3D world) medieval battle game in C# + MonoGame (DesktopGL4), inspired by the
"lead your army in person" genre. This is an original setting: no names, assets or factions from other games.

You fight in person as a soldier while you command your army as a general, and between battles you lead a mercenary company
through a war of seven realms on a campaign map: sieges, fiefs, prisoners, contracts, seasons and the rest of `docs/archive/ROADMAP.md`.

![In the ranks: field view on horseback before the lines meet](docs/images/field-horses.jpg)

**At a glance (November 2026)**
- **Battles of up to 3,000 men** on the field at once (Battle size setting), more waiting as reinforcements. You fight in the
  front rank (directional blows, parries, couched lances) and command every company yourself from above with a cursor while your captain keeps his guard. Your **notables** (named
  men, each with a skill) strengthen the company you post them to.
- **A war of seven realms** on a drawn continent of 81 provinces ringed by sea, each realm with its own heraldry, temper and four lines of troops:
  287 troops across seven cultures and common, plus 24 creatures (goblins, wolves, trolls, giant spiders, cave bears, wyverns, the dead).
- **A company that is your legacy:** named men on the roll, the fallen remembered, banner honours won and lost, a career from
  hired sword to king, and a captain with gear, skills, wounds and a name.
- **Ground that matters:** ridges, woods, fens, river lines, villages and hedgerows, with sight, cover, ambushes and an enemy
  that reads the field.
- **It moves:** animated men and horses, blows with weight, trampled earth, weather and light by the hour, fades and battle
  names (see "Design: motion and feel").
- **No bought art:** every sprite, mesh, sound and tune is generated in code; unit sprites are baked from code to editable PNGs (`Data/sprites/`).

### Screenshots

Taken in the game at 1280x720 with `IRONFIELD_SHOTS` and `IRONFIELD_CAMPAIGN_SHOTS` (software rendering, High quality).

| | |
|---|---|
| ![Command view of a big battle with stacked company flags](docs/images/landscape.jpg) | ![A pine wood seen from the command camera](docs/images/command-cav-charge.jpg) |
| **Command view:** about 750 men a side, an ambush in the feed. | **Woods:** low-poly pines; a wood hides men and halves a horse's pace. |
| ![A troll and goblins with wolves](docs/images/gallery-troll.jpg) | ![The ground map overlay in command view](docs/images/ground-map.jpg) |
| **Creatures:** trolls, goblins, wolves, spiders, bears and wyverns fight by their own rules. | **Ground map (M):** every kind of ground in its colour, with height lines. |
| ![The campaign map](docs/images/campaign-map.jpg) | ![The realm map with seven realms in colour](docs/images/campaign-atlas.jpg) |
| **Campaign map:** towns, brigands and your company. | **Realm map (M):** seven realms and their borders. |
| ![The realms screen with seven banners](docs/images/campaign-realm.jpg) | ![An illustrated event](docs/images/campaign-event.jpg) |
| **Realms (R):** heraldry, troops and relations. | **Events:** an illustrated scene with choices. |
| ![The battle report after a victory](docs/images/campaign-results.jpg) | ![The captain sheet with the skill tree](docs/images/campaign-skills.jpg) |
| **After the battle:** the tally, spoils, your companies and skills that rose. | **Captain sheet (K):** ten skills, their perks and your record. |
| ![A winter campaign map under snow](docs/images/campaign-winter.jpg) | ![A siege assault at a town wall at night](docs/images/campaign-siege.jpg) |
| **Winter:** snow on the map; the march slows and rations double. | **Sieges:** an assault on a town wall; climb at the ladders or batter the gate. |

## Build / run / test

```sh
dotnet build
dotnet run                 # play
dotnet run -- --selftest   # headless: mechanics, battles, sieges, campaigns, saves and replays
dotnet run -- --selftest SiegeBattle   # one test by name
dotnet run -- --balance 4  # telemetry: N headless campaigns (and a stand-in captain's career pacing) and battles -> balance/*.csv
dotnet run -- --replay     # play back your last battle (replays/last-battle.json) and check it ends the same way
dotnet run -- --gpu-report # draw a battle at each quality; writes gpu-report.txt (driver, shaders, fps)
dotnet run -c Release -- --bench 1500  # headless N-a-side battle: ms per tick for each stage of the simulation
```

You need .NET SDK 10 (`net10.0`). On Ubuntu 24.04 `apt-get install dotnet-sdk-10.0` works (no Microsoft feed needed).
Unit sprites are PNGs in `Data/sprites/`, baked from the painting code (`--bake-sprites`); terrain and the font are generated in code. Troops come from `Data/troops.json`.
**Design language:** see [`docs/DESIGN.md`](docs/DESIGN.md) (art direction, unit painting rules, heraldry, tiers, UI tokens).
**Roadmap:** see [`docs/archive/ROADMAP.md`](docs/archive/ROADMAP.md) (what comes next, in what order, and why).
**Campaign:** see [`docs/CAMPAIGN.md`](docs/CAMPAIGN.md) (map, companies, XP and upgrades, economy, AI, battle hand-off; "As built" at the end).
**The player fantasy:** see [`docs/archive/LEGACY.md`](docs/archive/LEGACY.md) (your company is your legacy). **Other plans, all built:**
[`COMBAT_OVERHAUL`](docs/archive/COMBAT_OVERHAUL.md), [`CREATURES`](docs/archive/CREATURES.md), [`SIDE_CONTENT`](docs/archive/SIDE_CONTENT.md),
[`PROGRESSION`](docs/archive/PROGRESSION.md), [`WORLD`](docs/archive/WORLD.md), [`TERRAIN`](docs/archive/TERRAIN.md), [`POLISH`](docs/archive/POLISH.md),
[`VISUALS`](docs/archive/VISUALS.md). **Developers:** [`docs/DEVELOPING.md`](docs/DEVELOPING.md) and [`CLAUDE.md`](CLAUDE.md).

Every launch opens with a short film (hold any key or mouse button for a second to skip it; the Cinematics setting turns it off; the settings and an idle title screen replay it). A first campaign starts with a **first fight**: Sergeant Alden teaches walking, striking, blocking and giving orders one at a time, nothing lost in it (hold Backspace to leave), then five steps on the map. Plan and files: docs/pre-demo/FIRST_HOUR.md.

The game opens on a **title screen**: New Campaign, Continue (latest save), Load (every campaign and its saves), Quick Battle (one random battle), Quit.
Each campaign keeps its own saves: the last three autosaves, a quicksave (F5) and saves you name (SAVE AS... in the Esc menu), each with a picture
of the map. LOAD... in the Esc menu opens any campaign. An Ironman campaign keeps one save.
To inspect the sprite atlas, run `IRONFIELD_DUMP_ATLAS=/path/atlas.png dotnet run`.
To render a few staged camera shots as PNGs and quit (works headless with `xvfb-run -a dotnet run`), set `IRONFIELD_SHOTS=/some/dir`
(`IRONFIELD_CAMPAIGN_SHOTS` does the same for the campaign screens). `IRONFIELD_WEATHER=hour,rain,fog` and `IRONFIELD_GROUND=river` set a quick battle's
weather and ground; `IRONFIELD_MEN=n` sets its men a side (default: half the Battle size setting).
`dotnet run -- --write-controls` writes `controls.json` with the default bindings.
Graphics quality: **F2** cycles High (shaders, sun shadows, post) / Medium (no shadows) / Low (fixed-function); `IRONFIELD_QUALITY=Low` picks one at start.
UI lab: **F3** on the title screen opens a gallery of interface concepts (left/right to page, Esc back).
Shaders are plain GLSL in `Shaders/` and need **no shader compiler** (no MGFXC, no Wine): see "Shaders" below.

## The campaign

**The heart of it:** you lead a free company in person. Every man you lose was someone you knew, and every honour on the
banner is one you earned (`docs/archive/LEGACY.md`).

**Your family:** a new captain has one, set by their birth: parents, an uncle's house and a brother or sister at home, and one
relative who leaves with you as your first named companion and your heir until you have children. See the tree from the
LORDS screen (`docs/FAMILY.md`). `dotnet run -c Release -- --village` plays the first story set piece, a raid on your home
village (`docs/SETPIECES.md`; not yet part of a campaign).

You are a free captain sworn to the Azure Crown in the west. It is at war with the Northmarch clans of the cold north, its long
border; the Crimson Compact in the middle fights the Eyries of Naryn, falconers of the eastern steppe who all fight on horseback. The Sunward
Emirates hold the dry south, the Saltmarsh League the fens and canals of the south-west, and the knight-brothers of the Order of the
Ashen Sun the south-east. Brigands, goblins and worse roam between them all. The land is about 1,200 km across, ringed by a sea you cross by ship from port to port (a port's HARBOUR tab: pay the fare and sail to the next port down the lane; nothing troubles you at sea yet),
with mountain ridges you cross by road at the passes; the minimap and the realm map (M) show the coast.
- **Map:** click to march, click a town or village to enter it, and click a party to chase it. P opens the party screen, Space pauses,
  1-3 set the speed (x1, x3, x8), F follows you, F5 saves, F9 loads, and Esc opens the menu. Every screen also has a button
  on the rail under the overview (FIND ME follows your company); while you besiege, the BESIEGING line on your card opens the siege. The camera works as in command view (WASD, Q/E, wheel,
  middle-drag), and the overview (top right) jumps the camera. Hover anything for details.
- **Big armies.** Campaign armies are three times the old size (`ArmyScale` in `Data/campaign.json`): you start with about 120 men
  and can lead several hundred late on; lords field 100-200, and companies hold up to 72 men. Prices per man are a third of
  the troop price, so the economy works out as before. **Battle size** (Settings, VIDEO tab: 400 / 800 / 1,500 / 3,000) is how many
  men stand on the field at once; the rest wait as reinforcements. The field grows with the armies.
- **Knight orders.** Each sits in its realm's capital: the Pyre (Brevon), the Wolfsworn (Skarlands), the Far Wing
  (Naryn) and the Pearl Company (Brinemere). Its **hall** (CHAPTER in the town) fills the screen: its missions pinned on a
  war table with place, pay, days and danger shown before you accept, one at a time. After 2 missions and at **150 renown**
  you may fight its trial duel and pay 400 crowns for a **licence**. No oath: serve whom you like and hold several.
  **Trusted** (5 missions, **350 renown**) and **Honoured** (9 missions, **600 renown**) are each won by one of its great
  works, which appears on the table once you have both. Each rank lets you take and train the next troop (tiers IV, V, VI);
  the Honoured may also call one of its armies for a week, once a month. War with its realm shuts the hall; fighting its men
  outside a war tears the licence up. Without a licence you can still hire a Pearl army (300 crowns a week) or buy the Far
  Wing's word of what is about (100 crowns, 3 days); near a Pyre army your wounded mend faster, and near the Wolfsworn a
  slain beast pays a share.
- **Your companies are yours alone.** There are no officers or wings under you: every company takes your orders, up to your
  rank's company cap (10 at most). Big enemy armies still fight in wings (a horse wing, two foot battles, bows, a reserve)
  under leaders of their own. Armies start about 130 m apart.
- **Companies persist.** A company is a banner of one role (foot, spears, bows or horse) holding **stacks** of troops, each with its own
  XP pool. Men are **promoted one at a time** along `troops.json`: into tier I-III anywhere, even in camp, and into tier IV and up only in a town's
  training yard, your own fief's yard, or anywhere with the Drillmaster perk. Click a stack in the party screen and promote
  1, 5 or every ready man into any branch. A man promoted out of the company's role joins a company of his new role, or founds one.
  A mixed company fights as one squad. Companies keep an origin, a banner, a ledger of their last fights and up to three **honours**
  (Unbroken, Horse-breakers, Old Hands, Stormers, Bloodied) that change how they fight. Saves from before this (version 3 and older) are refused.
- **The roll:** **named men** are rare and earned in battle; nobody starts with one. At most one man earns a name from a
  battle (a captain felled, 8 kills, or sometimes after a bloody win), at least four days after the last, with no more than
  twelve named men alive and six to a company (ROLL on its card in the party screen). A named man is one of the men of his
  stack: he shares its losses (a little less often killed), is promoted before the others, and goes where his men go. In a
  fought battle he is a real man in the front rank (a gold mark over him near you: red-orange when he is out for vengeance,
  green for a lad) and earns his own deeds. When one is hard pressed near you an alert says so; they call out when they fell
  a captain or a rider, when a brother falls, and when you pull one out. A company's banner carries its honours as gold
  streamers, and a fringe after ten battles. Those lost are kept for ever on the stone in the camp and under THE FALLEN,
  named first in the battle report, and each costs his company cohesion. The party screen keeps THE LAST BATTLE under the
  companies: the field, won or lost, kills and losses, and a card for each named man it touched. The household tab gives
  each companion a full card.
- **Notables:** every named man has a skill: Shield-bearer (blocks more blows), Reaver (strikes harder), Rallier (holds its
  nerve), Pathfinder (moves faster, tires slower), Marksman (shoots truer and quicker, bowmen) or Lancer (charges harder,
  horsemen). Pick a company on the party screen and click a face under **NOTABLE**: that company fights with his skill. One
  man a company, one company a man, and a hurt man gives nothing. You yourself give every company of yours a smaller boon
  (a little harder blows and steadier nerve, more with Leadership). The **Officers' Mess** perk makes notables' skills tell a
  quarter more. A posted notable who has fought 15 battles joins your household, if there is room.
- **The camp (C):** where the company is between battles. Each company keeps a fire with its banner, and its named men stand
  round it as they look in battle (the face over each is his); the hurt lie by the surgeon's tent. After a won field they cheer;
  after a lost one the fires are low and they stand apart. Click a man for his page: his face, nature, home, record, deeds, the
  men he is tied to (click one to go to him), and the four things you can do for him (mention, arm, send home, move), and a few words with him: how the men are (he tells you true:
  food, pay, the last fight, the company's spirit), where he is from, and the man he stands with. Every few days something happens
  among the named men (two rivals come to blows, brothers ask to stand together, an old man asks to go home) and you choose. The
  camp rites are worked here.
- **Banners:** design your own in the creator or the camp (BANNER): layers you drag, scale and turn, a brush, the whole standard from
  finial to horse tails, presets, and codes to share. Each company may have its own, lords march under their houses' arms, and parts are
  earned by deeds. Both sides carry a standard into battle: kill its bearer and stand over it to take it. Keep it, sell it, give it to your
  liege, send it home or burn it. They can take yours too.
- **The legend:** great battles are named and sewn on the company's banner as honours; a rout can lose one to the enemy until
  you win it back. Fame from your companies raises pay, recruits and the regard of lords. In battle, stand over a fallen named
  man to pull him out alive. THE LEGEND (R) lets you retire in glory or hand the company to a companion and play on.
- **The fallen:** THE BOOK OF THE FALLEN (from THE LEGEND or a company's roll) keeps every named man you lost, with his face, by
  battle or by company. A battle that costs named men leaves a cairn on the map where it was fought (twelve at most); ride by it
  and the company stops for them, once a season. A year to the day after a battle that cost three or more, the company
  remembers. The end of the campaign shows their faces. With THE CAPTAIN CAN DIE (settings, new campaigns) a captain struck down
  on a lost field may die (1 in 6): the senior companion from the ranks takes command, and with none the war is over.
- **Cultures:** every troop is of one of the seven cultures or common (`Data/troops.json`), and each realm has a culture (`Data/factions.json`).
  A village raises its own culture's men whoever holds it (clansmen in the north, levies in the south), and they form companies of their own
  people. Men train into common troops or their own culture's lines only, and a culture's elite lines (tier V and up) need one of its towns
  in your realm. Foreign mercenaries are the other way to field another culture's elites.
- **Lords and companions:** every lord is a character with traits (Honourable, Cruel, Cautious, Reckless, Greedy, ...) that drive what he
  does, and an opinion of you with the memories behind it ("you beat me in the field", "you set me free without ransom"); opinions fade
  with time. A lord who thinks ill of you keeps his villages' recruits from you. Every lord belongs to a **house** (House Vael: its members
  share a family name such as "the Grim") with a family around him: a wife or husband, children who grow up, maybe a brother or
  sister. Some houses are led by ladies. A lord who falls in battle or dies of old age passes his banner and half his grudges to
  the next of his house (eldest grown son, then daughter, then brother or sister, then widow); a house with nobody left dies out
  and a new lord takes the banner. People age each year (120 days), marry within their realm and have children. The L screen
  shows each lord's face, house, and his family on hover. Every lord has a painted portrait on his house's arms: it greys and
  lines with age, carries his scars, crowns a ruler, and its brows and mouth show what he thinks of you. Posted notables who live through 15 battles, and wanderers found in town taverns, join your household as **companions**
  (quartermaster, surgeon, scout, drillmaster or steward) and lead a company into battle as a hero. L opens the lords and companions screen.
  Each is a person (docs/COMPANIONS.md): a manner of speech, something they love and loathe, spirits, an ambition, and a bond with you that
  grows as you talk and fight together. In the camp (C) they stand before the fires: click one to talk, ask counsel, or give work (errands,
  a fief to keep, what they want of life). A mark over a head means that companion wants a word with you. **The stone** at the edge of
  the camp keeps the companions you have lost: cut words for them, and pour a drink now and then.
- **Talking to lords:** ride up to a friendly lord, meet one in a hall, or click one on the L screen when he is near or your
  prisoner (TALK in CAPTIVES too). The place fills the screen with the lord standing in it, and you answer in spoken lines (keys 1-9).
  Ask for news (it marks a place on the map), work or a loan; where he must be persuaded you choose how to put it, and a word tells the odds.
- **Favours:** a lord you work for, fight beside or help owes you, up to three favours. Spend them on his men riding with you for
  a week, a company lent for a fortnight, a council vote, safe passage, a word with his king, esquires or horses. A lord who likes you
  gives one on trust, and you owe him; debts and loans left unpaid are remembered. A prisoner you free owes you two.
- **Lords among themselves:** lords remember each other as they remember you (fought side by side, slew my kin, took my seat,
  married into my house, came to blows). On top of that sit **bonds**: kin (one house, or by marriage), **feud** (a lord slain by
  another lord's men sets his house against the killer's; heirs inherit it, and a marriage between the houses ends it), friend
  and rival. Friends ride in each other's armies and relieve each other first; feuding lords of one realm who meet come to blows.
  The L screen and the talk screen show a lord's bonds.
- **What lords want:** each lord wants one thing at a time, from his nature and his lot: land of his own, revenge on a house,
  an end to the war, the marshal's staff, gold, a match for his daughter, a great battle won, or a monster gone from his land.
  Ask him to learn it. Bring it about (win the battle, clear the lair, make the peace, slay his enemy, wed his daughter) and he
  thinks much better of you. A want drives him too: revenge picks his prey, lords who want peace press their realm for it, and
  a lord who wants land votes for himself at the council. Promise to help and fail within 40 days, and he remembers you broke
  your word.
- **Halls and feasts:** a town's or castle's HALL shows who is there: the lords resting at it and the kin of the house whose seat
  it is, each with TALK. In a hall of your own you can **hold a feast** (once a month; 80 crowns and 40 a guest) for up to five
  friendly lords near enough to come: each thinks better of you and the guests warm to each other, but rivals or feuding lords
  at one table may quarrel.
- **Marriage:** while you are unwed, an unwed grown woman of a house (lord or kin) can be courted: COURT HER three times, on
  different days, then ASK FOR HER HAND from her father or the head of her house. The match brings a dowry, makes her whole
  house your kin (they think much better of you), raises the house's prestige and pleases her realm's lords. Lords' houses marry
  among themselves each year too.
- **Each people's weapons:** the realms' soldiers carry their own makes of sword, axe, spear, bow and the rest, put together from parts. They look different and differ a little in reach, speed, blow and armour piercing.
- **Towns:** train, hire mercenaries, buy horses and food, kit yourself out at the armourer (MARKET tab: weapons from spear to crossbow, shields, armour, helms and horses; stock changes weekly, heavy pieces need the Arms skill, the best need a rank; worn gear can be swapped; castles stock pieces worth up to 900, villages up to 300). You start in a gambeson, a kettle hat and a round shield; your armour is the sum of what you wear, body and helm, each scaled by its quality, rest to heal, sell prisoners
  and ransom lords, sign or end contracts, and take work from the steward's board: notices each with a patron and their story (some in HASTE: less time, more pay), which you haggle over and seal; handing one in, you choose how to be paid (hunt a lord, clear brigands, guard a village, scout a town; a **free company** can also patrol villages, carry grain or letters, drill a militia, survey a site or hunt wolves, while war jobs and ransom runs go only to those sworn to the realm;
  take a castle). **Villages:** each belongs to one castle or town, its holder: its men fill the holder's muster, its harvest the granary and its foals the stables, so stripping or burning villages starves the castle (its stores, its muster and its garrison's refill) before a siege. A castle's garrison rides out at brigands near its villages when it clearly outnumbers them. Villages: recruit (levies, or clansmen in the north), buy or forage food. Towns are rare (about three a realm) and castles common, in three sizes: tower houses, castles and great castles (bigger
  garrisons, walls and income). **Castles:** the **MUSTER** (the recruits of every village the castle holds, in one place, with the castellan's 15% cut; remounts from its stables; cheap food from its granary while its stores last; and its yard, which promotes men up to tier V), rest, prisoners and contracts, and (if you serve the castle's realm or hold it, with renown) **Elites**: noble recruits, on foot or mounted, who are the only way to field knights besides knighting a veteran. No amount of drill turns common troops (levies, sergeants, lancers) into noble ones (knights, paladins, order brothers): the upgrade panel says NOBLE BIRTH ONLY (docs/pre-demo/NOBILITY.md).
- **Sieges:** ride to an enemy town or castle and besiege it. After a night your men have ladders and a ram; assault the walls (an on-foot
  battle: climb at the ladders, batter the gate, defenders on the walkway) or wait while the garrison starves. A seat you capture as a sworn
  vassal becomes your **fief** (your first at once, later ones by the council's vote): weekly income, and a garrison you can strengthen
  with your own companies. Before you swear fealty the realm keeps it and pays you a captor's purse. Lords besiege and retake seats too.
- **Fiefs live:** each has **prosperity** (it scales income and recruits; raids and sieges hurt it) and **unrest** (foreign rule,
  high taxes, sieges and raids raise it; a garrison, a chapel and low taxes calm it). At 70 unrest rebels take the field; at 100 the place
  goes over to the realm of its own people. In your fief's FIEF tab set **taxes** and raise **buildings**: training yard, barracks (a
  culture's elite tiers need one), walls, market, granary, stables, chapel and watchtower. AI realms build too. As a count with two fiefs
  you can give one to a companion and make him your **vassal**, with standing orders (defend my lands, follow me, join the host); lords who
  hate their liege may defect to a ruler they like.
- **War and peace:** wars wear realms down (losses, lost seats, time). A weary realm sues for peace on the winner's terms: a plain
  truce, gold over four weeks, a seat handed over, or **tribute** (a quarter of its income, and it fights its overlord's wars). Realms at
  rest pick new wars. The marshal **musters hosts** of the lords who respect him, and as a vassal you are **summoned**: come within four
  days to win his favour. As king you declare war, offer peace on terms (only as far as you are ahead), and ally against a shared enemy;
  your tributaries' land counts toward victory.
- **Events:** about twice a week something happens that fits where you are and what you have done: on the road (a ford's toll,
  a broken axle, a webbed forest road), at the evening's camp (your named men quarrel, ask, bet, mourn), on reaching a place, after a
  fight, with the week's letters (a lord's favour or plot, a fief's hunger). The map pauses and a book opens: the scene, the
  people in it, and your choices with what they cost. Some are **checks**: your skill (or a man's battles and nature) against the
  task, shown as odds (NEAR SURE to DESPERATE); the roll is the odds you were shown. The next page tells what came of it and what
  changed. Some answers have a sequel days later. From day 90 a big brigand band can crown a **brigand king** who burns villages (the next not for 120 days after he falls; a bounty on him has no time limit). He flies a banner of his own, his host knots his colour on their arms, and if you beat him the banner is yours. His host swells every day, up to about 470 better-armed men; for two months no AI army fights him, so he is yours to stop early or to face at full strength. A bad
  revolt can raise a **pretender** who will take the town if you do not beat him. Events are data in `Data/events/*.json`.
- **The Underlain:** three old things lie bound under stones: Sallow in the marsh, Harrock in the forest, Gorm in the high
  country. Magic worked near a stone drains the land until it breaks. Ride to a stone to read its weakness. Taverns talk of them,
  and monsters leave tracks you can follow.
- **Between the towns:** ruins, shrines, standing stones, old battlefields, mines, hermits, watchtowers, springs and mills dot
  the map; ride to one to search, pray, rest or ask. Merchant caravans and pilgrims travel the roads: buy from them, ask their
  news, or rob them (their realm will not forget). Village elders ask for small jobs anyone may take (wolves, goblins, a
  stolen daughter, grain, militia drill); towns add caravan escorts and ransoms; lords may send you after a lost sword.
- **Monsters:** the wilds are thick with them, and no monster is led by a man. A goblin holdout is ruled by its Goblin Chieftain,
  gains archers and hobgoblins well before it is full, then warg riders and a boss, and its blades bite through some armour;
  a wolf pack runs behind an alpha; spider nests in the deep woods breed, send hunting bands out at night and are ruled by a
  Brood Mother who lays spiderlings as she fights; cave bears sleep by night and maul anyone who strays near by day; trolls
  hunt by night; and wyverns roost in the hills and hunt by day, ravaging villages and carrying off flocks. In battle a spider's
  bite poisons (it works through armour until it wears off) and its web pins men where they stand; a bear wounded past half its
  life rages, striking harder and faster; a wyvern flies out of reach of every blade, dives to strike with its sting and climbs
  away, so bring bows, and you cannot outrun one. Each kind fights for its leader: kill it and the rest waver.
- **Fog of war:** land you have never seen lies under cloud; land you have left is dimmed. Parties show only within sight
  of your company, your towns and castles, or on a job you took; a hold or den stays on the map once found. A Scout
  companion sees a quarter further; the top of a watchtower doubles your sight for two days.
- **Holds** (goblin holds, bandit camps, dens) fight you only when you click them: marching past or over one is safe.
- **Letting you pass:** an enemy paid or talked into letting you go leaves you be for two days.
- **Your record:** your deeds stay in the realm tab's chronicle, and when the war ends a summary tells what you did.
  A weary enemy may send an envoy to sue a king for peace.
- **Town life:** the tavern has a wanderer now and then and rumours of real things nearby (ride there from the list).
  A tournament is a short fight in the lists with your captain and six of your best men: blunt weapons, no deaths, a purse.
- **Prisoners** follow you (they slow you and eat): sell, recruit or free them. Lords you beat may be captured and ransomed.
- **Seasons and food:** winter slows the march, slows healing and doubles rations; starving men lose cohesion and desert. Your liege's towns feed you.
- **Seven realms:** wars and truces are per pair, and realms go to war with their neighbours; two realms fighting the same
  stronger realm tend to ally, and a realm that holds too much (30% of the seats with seven realms) unites its neighbours against
  it. Each realm has a temper: the Eyries and the Northmarch are quick to war, the Saltmarsh League and the Collegium of Qadir
  keep full garrisons and take terms readily, the Eyries dislike sieges, and the Order of the Ashen Sun hunts goblins, beasts
  and the dead before men. A new campaign asks which realm your company starts in. Each realm has its own
  heraldry and its own troops in all four lines, in its own kit: turbans, lamellar and camel riders in the south, fur-brimmed helms and
  feather crests and wing-cut capes on the steppe, brigandines and tall pavises in the Saltmarsh League, white surcoats in the Order. The four younger
  realms' men may also train as their kin's troops (a Sunward man may become a Crimson greatsword, never an Azure man-at-arms).
  Every realm starts its bows and horse with its own tier II men (the Crown's town crossbows and squires, Northmarch hunters and
  fell riders, Sunward slingers and camel scouts, the Eyries' Kestrel Bows, League militia crossbows and light horse, Order
  pilgrims). Off the lines each realm has branches to promote into: Sunward slingers, camel lancers, naffatun fire-throwers and
  dervishes; the Eyries' Talon lancers and Shrikes; League marines, pavise spears and free companions; the Order's hammer
  brothers and turcopoles. The upgrade panel shows only the branches your men's culture may enter.
- **Encounters:** attack (the battle opens in a **deployment phase**: arrange your lines in your third of the field, then Space or START), auto-resolve,
  retreat (a rearguard pays), or pay brigands off. Esc in a campaign battle lets you **withdraw**. The encounter shows the field you would
  fight on (its ground, the hour and the weather) with both sides drawn up on it, and under AUTO-RESOLVE its likely outcome (how often you
  would win and how many of yours would fall, from forty tries on paper); the strength bar and the odds above weigh what auto-resolve weighs.
  Auto-resolve weighs great beasts (ogres, trolls, bears, wyverns, the brood mother) as the battles go: drill buys foot little against them,
  a crowd of foot adds little past ninety men (they break), and bows, horse and mages count far more. A company of 200-300 can beat
  six ogres, three wyverns or (better by day) six trolls, and pays for it in men; ogres never break and unnerve men near them.
- **Duels:** meeting a lord, **CHALLENGE** him to single combat between the armies (on foot, the two of you, a fall is a yield). A cautious lord refuses, and one whose army is half again as strong as yours sees no need unless he is reckless or honourable. Win: +10 renown and his men start the battle 15 morale down. Lose: you are wounded and lead the battle from the rear. One duel an encounter.
- **Results:** the fallen split into killed and wounded (heavier armour survives more often). Then come XP, loot, ransom, bounty, renown and captured horses. Most loot comes as goods (arms, armour, harness, silver plate, trinkets, furs) to sell in a town's MARKET; each town pays a third more for one kind each week, and about a third of the loot comes as crowns at once. There is sometimes also a piece of the beaten leader's gear to take (sure if you cut down a lord; a tournament win may give a prize too).
  If you fall you are wounded, and command from the rear for a few days; if your army also loses, you are captured and ransomed.
- **The world runs without you.** Lords recruit, refit, upgrade (same rules and prices), patrol, hunt, flee and muster hosts, and
  march for the front rather than idling at home, so realms fight each other whether or not you are there. Brigands are very
  common — around 190 bands on the enlarged map, spawning in several a day — and grow with the campaign: a late band is a real
  fight, not loot. At war a realm gathers its lords into **armies** of up to six under one leader (the marshal when he can ride):
  they muster, march at the pace of the slowest, fight side by side, and besiege an enemy seat (turning on a weaker one if it is too
  strong), or ride to relieve a seat of their own under siege. Lords put their work first: one in an army, at a siege, going to
  refit or following you rides past brigands and goblins unless they fall on him, and a free lord at war only hunts rabble on
  his own realm's land. Roaming brigands near you outnumber you, up to 150 men, and their men
  are worth half as much again as yours; they have no captain to cut down. Rabble is slow (brigand bands of tier II and below, goblins); trained bands (tier IV and up) are quicker
  than lords' men, and from tier III a band may be **robber knights**, all on horse and quicker still. Hover a lord to see
  whose army he rides in. Villages get threatened, the war score moves,
  the losing side sues for a 30-day truce, and the war resumes when it ends. Upkeep is weekly, a contract pays 85% of it (a company with no employer still takes in 25%), and unpaid men desert.
- **Big steps, not a treadmill.** Renown and your men's experience follow the odds: beating a weaker band earns and teaches little, beating a stronger host much more. **Milestones** pay once and are announced on the map: first victory, first lord beaten, first beast, a win against the odds, ten and thirty victories, your first walled seat (`Campaign/Milestones.cs`). Your men learn at 45% of the old rate, so a promotion is rarer. Harder work opens with rank: a town's board offers a bounty on an enemy lord only to a sworn sword, and the taking of a castle only to a vassal.
- **A career, from hired sword to king.** Your **rank** rises: Free Company → Sworn Sword (a month in one realm's service; its recruits
  cost you half, and your liege pays a weekly retainer) → the noble titles, which your ruler grants when you ask (R, THE PEERAGE): **Knight**
  (swear fealty at 150 renown; hold land, vote in council) → **Baron** (one seat; knight your companions, call the levy) → **Count** (two seats;
  raise vassals, propose wars, hold court, declare independence) → **Duke** (four seats and a town; call banners, make vassals counts). Each
  people has its own names for them, every lord holds one, and each adds tax, men and votes. A count or duke with 750 renown may be elected
  **Marshal** (name the realm's objective) → King (declare
  independence from a town you hold: your fiefs become a new realm at war with your old liege, and lords who like you more than him follow).
  Every realm's **council** sits each fortnight to grant captured seats, elect a marshal and vote on war. A king declares war and offers
  peace himself. The council also fills the **court**: steward, chancellor, spymaster, master of horse and warden (each people has its own words), each
  a perk for the realm while held, granted by the ruler for four councils; a count or better may ask for one (a stipend and a perk of your own), a
  king grants them, and lords who wanted a chair and were passed over remember it (the COURT tab of the realm screen).
  **You win** when your realm holds 60% of the provinces while you are its king or marshal (play on after); a king whose
  realm loses its last seat has lost. R opens the realm screen: every realm, their relations and the chronicle, with your career and your acts on its second tab. M opens the realm map: every province in its
  realm's colour, the borders between realms, the towns and you, with the realms listed by the land they hold; click it to look there.
- **Progression is spelled out.** The captain panel shows your **rank** and one clear **next step**
  — promote your ready men, choose a perk, see a steward for work, buy food — and arriving in a town opens the tab that step
  names. You can field up to **10 companies** right away; **Renown** raises your total troop count (men limit); a bar under the captain
  panel shows the next rise and how far off it is, and the results screen repeats it after every battle.
- **Captain skills:** ten skills (Leadership, Tactics, Logistics, Training, Medicine, Stewardship, Charm, Arms, Riding, Bowcraft) rise by doing what
  they name: commanding, winning against the odds, marching, promoting men, healing them, ruling fiefs, winning goodwill and ransoms,
  your own kills and parries on foot, your kills and lance hits from the saddle, and your arrows. Every 25 points opens a perk on that branch, in tiers: tier I at 25, II at 50, III at 75, and at 100 a crowned capstone that needs two other perks of the branch (50 in all: Bannerman, Iron Will, Tactician, Siegecraft,
  Quartermaster, Drillmaster, Cheap Steel, Surgeon, Tax Roll, Silver Tongue, Ransom Broker, War Cry, Duellist, Lancer, Marksman, ... and the capstones Warlord, Master of War, Champion, Deadeye ...). Heavy
  gear needs Arms, great horses Riding, the war bow Bowcraft. K opens the skill tree; in a friendly town you can forget a taken perk (click it twice) for 150 crowns, 150 more each time. The battle report lists each skill that rose. A fall in battle may leave a lasting wound (a scar, a bad knee, a broken hand, a lost eye); Medicine and a surgeon make it rarer, and resting at a healing spring mends all but scars. What you do earns you a name: Lionheart, Steadfast, Merciful, Ruthless or Coward. Names come and go with your record, lords like or dislike them by their own nature, and each brings its own events. A year is 120 days; past 45 your arm weakens each season but you learn to lead faster. A new campaign opens the **character creator** (seven steps beside your captain, who acts out each step: stands for the homeland, marches out, lives the past, shows how they fight, turns their face to you and raises the blade for the oath, and cheers each choice; and a ledger of what each choice gives): your homeland (the realm you were born in: you start at its capital, sworn to no one, in its colours and, until your road arms you, in a poor man's kit of its cut; there is no free-company choice, every captain starts unaffiliated), then birth, past and fighting road, **all three different for every homeland**: your people ask their own questions and offer their own answers (the table below). A birth or past gives skills, men, gear or crowns, usually a free perk, and rules of its own that last the campaign (cheaper passage, forage in the desert, a company that eats less, lords who take your challenge), some with a price attached; every past brings a story event of its own after the first fortnight. Most also lay a **boon** on the map: a small buff your company carries into every battle, for the whole campaign (LASTING) or its first weeks; the ledger lists them and they show among the buff chips on the map. A road sets your skills and your starting weapons, armour and mount (a lance, a war boar, a bow from the saddle, a pike, a maul). Last come your face (yours in every battle; random faces and names follow your people), your banner and the oath, which ends in your people's words. ROLL THE DICE draws it all at random. Origins live in `Data/origins.json`. Each rank gives you something: a free perk as a Sworn Sword; from Vassal a household guard in your colours (15 men of tier III; 25 of tier IV as a Lord; mounted as Marshal; 40 tier V knights as King) that takes no slot, never deserts, refills itself and follows you in battle; a Lord's banner reaches further; a King's first rally in a battle, the King's Charge, calls every broken company back. A free company with 400 renown that storms a town under contract may keep it and crown itself, at war with its paymaster. Past 300 renown people give you a title (the Bold, the Lionheart, Goblin-Bane...). Each battle from the campaign sets you two personal goals (slay their captain, fell five with your own hand, break their horse, no company routs, a quick win), shown under the top bar; each met is worth renown and skill. A man of yours carries your banner: if he falls, your men lose heart and your valour is gone until you or one of them picks it up. The first time you fall in a battle you are down, not out: rally (R) within four seconds to fight on at a quarter of your health. Balance numbers live in `Data/campaign.json`; names in `Data/names.json`.

Outlaws fight dirty: they strike harder from the side or behind and at a man still reeling. A gonne's ball shakes every man near where it lands. When you found your own order you choose its name, banner, armour, weapon and one power (realm screen, **Design its look**).

| Homeland | Birth | Past | Fighting road |
|---|---|---|---|
| Brevon | Born in a Lesser House, Born on a Crownland Farm, Born on the Eastern March | Hedge Knight, Tourney Champion, Disinherited Heir, Lord's Steward | Lance and Saddle, Sword and Heater, Mace and Mail |
| Vespra | Born to a Signoria Family, Born in the Condotta Train, Born in the Armourers' Row | Sellsword, Militia Drill Master, Hired Blade, Witch's Runner | The Greatsword, Guild Halberd, The Long Bow, Duelling Sword |
| The Skarlands | Born in a Fjord Longhouse, Born in the Snow Holts, Fostered in a Jarl's Hall | Wolfshead, Sea-Reaver, Skald, Beast Hunter | Axe and Round Shield, The Atgeir, Throwing Axes, Boar and Spear |
| Qadir | Born in the Glassworks, Born in the Black Tents, Born Under Lateen Sails | Collegium Physician, Collegium Engineer, Star-Tower Student, Caravan Guard | Javelins and Dhal, Scimitar and Dhal, The Horn Bow, Fire Pots |
| Naryn | Born in a Felt Tent, Born on the Salt Sea, Raised as the Khan's Hostage | Deserter of the Tumen, Horse Thief, Kheshig Night Guard, Drover | Bow from the Saddle, Sabre and Kalkan, The Hooked Lance |
| Brinemere | Born in a Counting House, Born in a Fen Village, Born in the Arsenal Yards | Fen Poacher, Galley Marine, Guild Factor, Canal Watch Captain | The Guild Pike, Crossbow and Pavise, Boarding Axe and Buckler, Barbed Harpoons |
| Tarn | Left at the Chapter Gate, Born Under the Pass Gate, Born in the High Canyons | Returned Pilgrim, Sworn Penitent, Grave-Warden, Lapsed Novice | The Chapter Maul, Ash-Iron Kite, Pilgrim's Staff |

## The land under threat

Villages burn. Brigand bands go looking for one when nothing better is in reach, goblins and beasts fall on them, and an enemy
lord at war puts them to the torch. A sack takes twelve hours: a red cry shows over the village with the hours left (yours, your
employer's and your homeland's stay on the screen's edge). Drive the raiders off in time and the village remembers you; fail and
it is ashes for 25 days, giving no recruits, food or rent, while brigands come away with new hands. Brigands are bold: bands
near your strength will come for you. A new company, or a beaten one, is let be for four days.

## Controls

Press **F1** in game for the list. It shows only what is not already on the screen: orders, formations, speeds, the
ground map, forms and the relic all sit on buttons or one of the two rings (each button and slot shows its key, and the
old keys still work as shortcuts). Every key below is a default: rebind in `controls.json`
(`dotnet run -- --write-controls` writes a template with every action, plus `MouseSensitivity` and `InvertMouseY`).
Keys are MonoGame `Keys` names (`W`, `LeftShift`, `F1`...) or `LMB`/`RMB`/`MMB`/`MB4`/`MB5`, `SHIFT`, `CTRL`, `ALT`, `ESC`, digits.

**Field view** (you fight; third-person camera, mouse wheel zooms it). You start **on horseback**.
- **First or third person:** V (or F4) changes the view; so does the mouse wheel rolled in past its nearest, or out again. The
  chip at the bottom centre always shows the key and which view you are in, and the game remembers it. First person needs
  quality Medium or better. Field of view, head bob and blood on the lens are in settings, CONTROLS.
  In the command views V is still SPACING.
- Mounted: W/S rein (speed up / slow, back up), A/D turn the horse (the view turns with it), Shift gallop, Q couch the lance (needs speed), E dismount (when nearly still).
  You turn in the saddle to look and strike about 75° either side; look further round and the horse is brought round with you
  (you never face more than about 110° from its head: `Battle.MountTwist`, `MountReach`).
  The mouse looks around freely: you strike where you look, not where the horse points.
- On foot: WASD move, Shift sprint, E mount a loose horse within reach (yours, a fallen rider's, or the enemy's). Prompts appear on screen.
- **Attack direction** comes from the way the mouse last moved: up = overhead, down = thrust, left/right = side cuts.
  The gold chevron at the crosshair shows it; a blow coming at you from a side is a red chevron with a pale second one beyond it.
  Every chevron has a dark edge. Settings, SCREEN: AIMING MARK turns the mark off and HIGH CONTRAST MARK draws it brighter with a
  heavier edge for busy ground. LMB hold+release attacks (longer hold hits harder).
- RMB block (front only). A shield stops any direction at a stamina cost; blocking **in the direction the blow comes from**
  (red chevron) is a **parry**: free, and it staggers the attacker. RMB while winding up cancels the swing (feint).
- R rally. **Hold MMB (or Z) for the order ring**: eight pictures round the reticle; lean the mouse toward one, release to give it (time slows while it is open).
- **Hold Q for the captain's ring** (tap Q still couches the lance): swap weapon, the relic, mount or dismount,
  couch. Each slot says why it is greyed. N and Backspace still do them directly.
- **Who listens:** the foot by where it stands facing the enemy: 1 left, 2 centre, 3 right (each a third of your foot companies, ranked across the field; a company near the edge of two wings keeps the one it had until it has clearly crossed). 4 bows, 5 horse, 6 mages, 0 everyone (Shift adds a group). The chips at the bottom right show them; a chosen arm's chip glows gold.
- **Orders go where you look:** C sends them at the enemy company under the reticle (else at the nearest); tap H to hold in
  place, or hold H and let go to draw them up on the ground you look at (a gold marker and each man's place show first).

**Command view** (Tab; the battle runs at its own speed: Space pauses, `[` `]` or the bars on the plate at the top pick x0.25 to x3).
Your captain keeps his guard while you are away (he blocks, he never strikes), and his plate at the bottom left turns red
when blows come at him; FIGHT on it (or Tab) steps back into him, a click on his picture looks at him.
- The **company cards** run along the bottom; a chosen company's card has a gold frame and tab while the
  others dim, its flag glows with a gold pointer over it, and its men stand in a gold box on the ground (in both views).
- The **order deck** (bottom right) is a grid of picture buttons for the companies chosen, in three groups: fighting (left:
  charge, engage, and FIRE for bows, STAKES for longbows, CAST for mages), marching (top right) and the company's own business
  (under it: SHAPE, which fans out the formations, spacing, SPLIT, FOLD IN, RELIEVE).
- In a fight, the tab at the end of the cards shows how many companies you lead and how many wait in reserve; hover it to call one up.
  What they are doing is lit gold; hover a button for its name, key and what it does. ATTACK MOVE, then a click: march
  there and charge whoever comes near.
- MMB drag turns and tilts the camera; the wheel zooms toward the cursor.
- LMB select a squad, drag a box to select several (Shift adds). Click a unit card to select it, double-click to jump the camera to it.
- RMB click moves (keeps the current width; several companies keep the order they stand in, turned as one to face the enemy), RMB drag draws the formation line with a preview of every man's spot (drawn left to right it faces away from you, right to left toward you),
  RMB on an enemy squad attacks it (red line; hovered enemies are ringed). Companies march to a new place as a block, at their
  slowest man's pace, wheeling no faster than the outer file can walk and waiting for men who fall behind; a turn of more than
  a third about-faces on the spot. Charges, broken ranks, mobs, companies in contact and those pathing round water or hedges go as before.
- WASD or the screen edges pan, Q/E, the TURN buttons under the minimap (hold) or middle-drag orbit (middle-drag also tilts),
  wheel zoom, click the minimap to jump there. GROUND under the minimap shows the ground map (M).
- With companies chosen, the order deck's title (`< NAME`) is a button back to all companies (0 or ~).

**Orders (both views):** in command view 1-9 toggle a company and 0 or ~ selects all; in fight view the numbers pick arms (above). With nothing selected, orders go to every company.
A company's number is fixed when the fight begins: one wiped out or folded into another leaves its number unused and no other
company's key moves (a tenth company has no number: pick its card). Companies of one troop are told apart by a numeral (ARCHERS I,
ARCHERS II...) on every card, ring and message. In deployment click a card's number to give that company another key: 0 stays
for all companies, a key an order already answers to is refused and says which, and a key another company holds is swapped.
Saved keys are checked by the same rules when a battle starts (`CompanyKeys.cs`).
**Command mode** (hold CTRL in the field view, or press it once when TOGGLE is chosen in the settings) gives you the mouse, the
company list and a bar of orders without lifting the camera; **TAB** lifts you to the overhead command view. F1 lists both, and
the tip after the first seconds of a fight says how to get back. The CONTROL HINTS setting turns off the passive key reminders
in combat (the opening strip, the camera keys, the F1 tag); alerts, prompts and what you have picked stay.
C charge, F follow me, G form a line on me, H hold position, T advance 15 m, B fall back 20 m (a short step back: the company
stays in the fight; the bar, deck and ring say BACK 20 M), V loose/tight spacing,
**J formation** (line, shield wall, square, wedge, loose), X archers fire at will / hold fire. Allied lords' companies follow their own AI general.

**The enemy's wings:** a big enemy army (and an AI side in a quick battle, with AI WINGS on) splits into wings under leaders:
horse on the flanks, two foot battles in front, bows skirmishing, spare foot in reserve. Each leader keeps a stance (hold,
advance, charge; guard or swing; loose, harass or screen; wait, plug or follow) that the AI general changes by the state of
the fight, and a leader's skill decides how well he keeps it. Your side has none of this: every company is yours to order.

**Company size:** a company is about 66 places: 60-70 men of the line, fewer of the better troops (a man of tier IV takes 1.3
places, tier VI 1.6), and horse about 48 places. Quick battles build their companies the same way.

**Captain combat:** a parry needs the guard raised just as the blow comes (within 0.35 s, up to 0.45 s with Arms); attacking into a blow from the mirrored side
**chambers** it. A parry opens a **riposte** for 0.45 s: a swing started then winds up twice as fast, hits a quarter harder, costs half
the stamina and cannot be blocked by men of tier III or lower. Swings started hard on the heels of the last form a **chain**: each link
costs 5 more stamina, the enemy reads the rhythm and blocks more often, and past the second link your blows no longer interrupt his
swing. Breath comes back only between blows; a swing with too little stamina is weak and slow. Arms (15 to 100) quickens your
blows by up to 15% and cuts their stamina cost by up to a quarter. **Ctrl** shield bash (a kick with two hands), **N** swaps to your second weapon (the greatsword at first; any weapon you own; two-handed blades on foot only). With a bow or crossbow in hand, hold attack to draw (the aim steadies), release to loose at the foe nearest your facing; arrows refill at your wagon. **E** with no horse in reach
whistles for the nearest loose horse of your side. **Esc** opens the menu (resume, controls, new battle, quit); Enter starts a new battle after the result.

## Design: soldier vs general

The core tension: **you are strongest as a leader when you are in the fight, but you can only control the fight from above.**

- **Leadership presence:** your troops within 12 m gain morale (routing ones recover faster). It is OFF in command view, but a living
  general still heartens his whole army a little (so the enemy captain's presence behind his line is no longer a free permanent edge).
- **Command view** slows time to x0.25 and gives RTS-style control, but your body stands idle and vulnerable.
- **Rally (R):** costs 30 stamina, 12 s cooldown. It gives +25 morale to allies within 15 m (+45 to routing ones, which usually brings them back).
- **Heroics:** your kills give nearby allies more morale than ordinary kills.
- **Leaders matter:** if you or the enemy captain dies, every unit on that side loses 16 morale. The enemy captain (red ring in command view) stays just behind his line, so killing him is a real tactical goal.
- **If you fall,** the battle continues and you command from afar at normal speed, without an aura.
- **The captain's valour** (a knight's power, distinct from leadership): it stirs as you fight and rises through five tiers
  (Kindled, Valour Knight, Valour Expert, Valour Master, Transcendent), each wall broken by a trial. The first wall also gives way
  after six won battles (a battle you fight yourself counts two); a won duel or a won tournament breaks the walls up to
  Valour Knight. At a wall the captain sheet (K) lists each trial that would break it and where to find one now (the nearest
  vigil site, a lord who would meet you). Hold ALT for the valour blade (tier II); valour armour from
  tier III; under 20 valour you are **spent** (blows 10% lighter, breath slower). Your lit blade breaks a working an enemy
  caster has begun. Carry the relic and raise it once a battle (BACKSPACE): a Rouse round you and valour for you.
- **The colour of Valour:** each person's burns in a colour of their own, theirs from the start; you learn it the first time
  you see it. The Black Flame burns its own over it.
- **Deeds of Valour:** no buttons of their own. While your Valour holds, spells take far less from you and nothing throws
  you. With the blade lit, each blow throws the men beside your mark and breaks shields; felling one makes you roar (they
  reel, your runners turn); running (tier III) you go through their ranks; standing, your companies near you hold.
- **Two paths:** the **Blade** is your aura. The **Banner** is your command: it grows from battles won with your men kept
  alive (higher tiers want cleaner or harder wins) and needs no aura. With any banner, the companies near you while you
  fight take heart. At each tier I-V of either path you take **one of two gifts** on the K sheet, for good (Second Wind or
  Hard Edge ... Tireless or Iron Banner). A Trusted or Honoured licence from a knight order lets you take both at one tier.
  You may advance in both paths. Enemy lords carry banners of their own; order knights carry aura.
- **Knights of Valour:** Brevon's noble horse carry a lesser Valour of their own, which grows as they rise: Gilded Squires
  (I) turn a little of each blow, Sunsteel Knights (II) fight with lit blades, and Oriflamme Knights (III) burn gold, bite
  through armour, cannot be thrown, and steady every company near them. It spends as they are struck and returns with a
  breath out of the fight.
  **Moments:** at your wall, fell an enemy champion of your tier or above and the wall breaks there and then: your tier
  rises for the rest of the fight, your valour fills and the men near you rally. Two lit blades within 3 m start a **clash
  of champions**: the men give you a ring, and blows between you land harder for up to 8 s. A Transcendent's light
  reaches 20 m and turns curses from the companies in it, and his lit blade cuts arrows from the air in front of him.
  Lords of your realm think better of a Valour Expert (+5) or Master (+10); brigands dread a Valour Master and run from
  him; a won duel brings half again the renown from a Valour Expert up.
- **Skar:** no front line and no bows of their own (their towns always have crossbows for hire). Every Skar man has a
  thick hide (arrows, bolts and thrown spears do nearly a third less). Their foot run far faster than other men, and a
  blow struck at the run hits harder and throws a man back. Great axes rise to tier IV; axe-and-shield and long-axe men
  stop at III. Their noble troops ride from castles: Tusksworn and Ironbristle Thanes on boar, Winterbear Jarls on bear.
  Their charge hits enormously hard, and foes close by lose heart. The Holtmen of the northern woods (to tier III) carry
  spears and throw nets that hold a rider or a great beast fast for a moment.
- **The Eyries of Naryn:** every man rides, and a company is small and dear (30 recruits, 16 Stormwings). Every mounted shooter
  carries a blade and draws it when the last shot is gone, fighting on as light horse; hold fire and order a charge to do
  it early. Shrikes and Butcherbirds stay in
  a melee. Their nobles ride through foot with the blade out; braced spears facing them stop it. An army with nobody on
  foot dismounts to storm or hold a wall.
- **The Hollow (Vespra's noble foot):** Signorial Cadets, Hollow Squires and Hollow Knights carry the Black Flame in three
  ranks. Every blow of theirs scorches the foe and the man beside him. Squires also drink a share of each blow back as
  health and burn the foes at their feet; Knights burst in black fire when they fall and call the foot near them to hold and
  hit harder. The flame has a price: a company that has not been at blows, or struck, for a few seconds is fed on by its own
  flame, very slowly and never to the death (down to a quarter of its health). Its first blow brings the fire back.
- **Morale and routing:** below 12 morale a unit routs and flees off the map (radius 95). It rallies again above 32, and a man who has
  broken twice stays broken. A side loses when it has no active, non-routing units.
- **Running them down:** once the field is won every company of yours chases the routing enemy (who no longer rally) until
  you end the pursuit; during the fight a company charging one that breaks stays after it. Pursuers outrun the fleeing.
  (Your horse still rein in mid-battle, below.)
- **Melee:** windup, strike, recover. A blow lands where the weapon or arrow actually touches: shields and blades stop what meets them, armour is by body part, and a blow can glance off. Hits interrupt windups. AI units block hits from the front by chance (Shieldmen 55%). A player block staggers the attacker; if stamina runs out, the guard breaks. Player swings cleave up to 3 targets.
- **Archers** shoot ballistic arrows that lead the target. They fire only when settled in formation, or on Charge. A man only looses if his shaft can clear the ground: bows lob over a crest or wall where they can, crossbows and thrown weapons need a flat line. Each man picks his own mark from every enemy company in range (the one you ordered first): men with no shield toward him, thin armour, the wounded, those coming at him and the near. A shaft costs a lightly armoured man about a third of his life and shakes him more than a blow of the same weight. Armour counts: a man in cloth falls to two or three arrows, one in plate takes a dozen or more, and crossbows need about half as many. Barding turns up to half of a shaft from a horse, and javelins and throwing axes punch harder into armour and shields than arrows do; with the lines locked, bows go on shooting the men behind those fighting. Loose spacing (V) reduces arrow hits, because hits are physical and not rolled.

## Design: how armies fight

The enemy's general plays the army he has, and your scouts say which kind it is as the armies draw up:

- **Mob** (goblins, brigands, ogres): no line, everyone in at once, every other band after your bows.
- **Pack** (wolves, spiders, bears): all of them round for your bows.
- **The dead:** one mass that comes on together.
- **War band** (Skarlanders): no reserve, early charge, wedges.
- **Knights:** their horse strikes in the first seconds, at your foot.
- **Wall** (crossbows and longbows): they stand and shoot for up to 100 seconds and make you come.
- **Riders** (the steppe): horse bows go at once, foot hangs back, lancers wait until a company of yours wavers.
- **Line:** everyone else: a line, a reserve and horse on a flank.

**Against horse bows:** they carry fewer arrows and shoot badly at a gallop. A shield turns at least half the arrows from the
front, so a shield wall outlasts them; their own side's trained foot does the same. Crossbows beat them, and horse that
reaches them stays on them.

## Design: position and plans

A battle is meant to be won by where you put your men, not by who has more of them (`BattlePlans.cs`).

- **The enemy has a plan**, told on the deployment screen and in the log. It is chosen for line armies (Line, Wall and Knights hosts) from what he fields.
  - **The anvil**: his shield foot stands in shield wall within bow range and his bows shoot. Charging the front fails; standing still loses the arrow duel. Walk up behind shields and send the horse wide round to his bows.
  - **The hammer**: his horse and one wing of foot come together, lapping round that end; the rest hang back. Stand in shield wall, let him break on it, then close in.
- **A set wall**: a company in shield wall or square that has held its ground for 4 s takes 30% less from blows to its front. It has to be ordered; standing idle gives nothing.
- **Caught between two**: a company pinned in front by one company and struck in the flank or rear by another loses its order and much of its nerve.
- **The army breaks**: with under 40% of its men still fighting, and clearly the worse off, an army runs. No fight goes on to the last man.

Measured on even armies (`--selftest PloysBite`, 12 seeds): no orders wins 4, a straight charge 1, the plan's answer 10.

## Design: cavalry

Cavalry comes in three tiers: **Outriders** (coursers), **Lancers** (warhorses) and **Knights** (caparisoned destriers);
the player rides a courser.
- **Momentum:** a horse has a heading and a speed. It accelerates, brakes and turns at limited rates (turning gets wider as it speeds up),
  so a charge needs room. AI riders steer toward a wished velocity (`Battle.Steer`); the player steers directly.
- **Speed bonus (Mount & Blade):** every melee blow gets `+5%` per m/s of closing speed above 2 m/s (shown under the crosshair as `+N% SPEED`).
- **Couched lance:** above 6 m/s a lance can be lowered (AI does it on a charge, the player presses Q). Anything that the point
  (1.0-2.7 m ahead of the horse) touches is hit for `10 + 4.2 x closing speed`, then the lance comes up. It drops again when the rider slows.
  A rider's ordinary blow in the melee reaches only as far as a footman's blade (1.9 m), so a stalled charge is not a free win.
- **Trample:** a horse running into an enemy footman at over 4 m/s knocks him down (stagger) and hurts him; every body slows the horse,
  and tight shield walls slow it more. The shock costs nearby friends morale.
- **Horse against foot is weight against weight:** a charge carries the horse's mass times its closing speed (a wedge 1.3x).
  A footman holds with his own body, but a man in his place in a formed company facing the horse also has the files behind him
  (up to three) at his back, times his footing (drill and order). If what he can brace outweighs the charge, the horse is stopped
  at the front rank and held to a walk for a moment; if not, it ploughs on, slowed by what it hit. Drilled men-at-arms in line stop
  knights head-on; levies, a company taken from behind or the flank, broken ranks or loose order (OPEN) let them through.
- **Bracing (Total War):** spearmen, and shieldmen holding a tight formation, stand still and set their points when horses come.
  A braced spear reaches further than a couched lance and hits the horse hard (`8 x` closing speed for spears), stopping the charge.
  Spearrunners also deal x1.8 damage to anything mounted. Arrows and spears often hit the horse instead of the rider.
- **Horses die:** a slain horse throws its rider (stagger, damage). Riders whose horse dies fight on foot. A killed rider leaves a loose horse.
- **Cycle charge (AI):** Charge → ride through the target → Withdraw (ride out ~4 s) → turn → Charge again. A rider that bogs down
  in a crowd (slow, near the target for 1.2 s) fights in place for 5 s and then pulls out. Cavalry on Hold counter-charge enemies within 15 m,
  and once a foe is in reach rein in and hack.
- **Riders in a standing fight:** a rider strikes down either side of his horse, and the horse's bulk that keeps foot off
  him gives him the same extra reach it gives them. Against men on foot his blow is harder to guard (x0.75) and lands
  heavier (x1.15), a lancer fights at his sidearm's pace (recover at most 0.6 s), and a footman's blow does not break his
  wind-up (`SaddleGuard`, `SaddleBlow`, `SaddleRecover` in BattleCombat.cs). Before this, horse that were not charging lost
  a standing fight to foot of their tier at about ten to one.
- **Archers hand to hand:** a shooter fights with a sidearm (a knife or short sword, `Fighter.Sidearm` 16 against an arming
  sword's 30, scaled by his Arms: `UnitType.SidearmDamage`/`MeleeDamage`). Before, his blow did his bow's damage, so a
  longbowman struck as hard as a man-at-arms and a company of archers could beat off a horse charge.
- **Horse against archers:** your horse sent at a company rein in and ride back to their rally point on Hold once it
  breaks (as many running as standing, or under a quarter still up), instead of riding on into the next enemy. Trained
  bows and better hold fire into a melee their own men are in (only rabble loose blind into it). A galloping horse is hard
  to lead: an arrow's aim scatters by a fifth of how far its mark moves in flight (`LeadError`), and an arrow in a horse
  does 0.6 of its damage (`HorseArrow`). A horse pays for a slope once (in `Move`; `Steer` once charged it again, so a charge
  up a stony rise crawled), and a rider following a route eases down only near its end (`Ride`'s `end`), not at each
  waypoint (a ride back held to a walk). Charging up a stony slope at bows is still slow and costly, as it should be.
- **Enemy horse:** waits wide on the far flank, then hunts the softest squad (archers first) when the lines meet or after 35 s.

## Design: troops, tiers and armies (campaign-ready)

- **Troops are data** (`Data/troops.json`, loaded by `Troops.cs`): stats, class, tier (I-VI; `Troops.MaxTier`), the troops each one
  **upgrades to**, campaign cost and upgrade XP, its horse, and its **look** (head, body, legs, feet, hands, shield, weapon,
  tabard, plume, cape). The self-test checks the tree: links exist, every upgrade raises the tier and is a better soldier,
  and every troop can be reached from Levies or Clansmen.
- **Weapon grades:** a weapon's kind says how it fights; its grade says how hard it hits. Crude (80% damage), soldier's
  (your start; every armourer), tempered (125%; castles and towns), knight's (155%; towns, or off a beaten lord) and
  master's (190%; a great smith, or off a champion or a duke). Knight's needs Arms (or Bowcraft) 35 and rank to buy,
  master's 60 and a higher rank. Prices climb steeply: an arming sword is 110 crowns, 1,550 tempered, 6,820 knight's and
  27,900 master's. A used piece sells for a small part of the asking price, so spoils never pay for the best.
- **Armour numbers** run from 2 (a linen tunic) through about 11 (a bear pelt), 17 (a gambeson), 23 (mail) and 33
  (plate) to 47 (a lord's harness). Armour and shields cost the square of their worth over 100: mail is cheap, plate
  3,600 crowns, a lord's harness over 30,000.
- **Armour by kind:** a man's body armour is cloth, padded, leather, mail, scale or plate, and a blow cuts, pierces or
  strikes blunt (swords and axes cut, a sword's thrust and spears pierce, maces and hammers are blunt). Plate turns most
  cuts and many points but rings under a mace; mail stops a cut better than a point; a padded coat softens a blunt blow.
  Trained swordsmen go for the point against plate. Every main people now has a heavy line off its tier III foot (maces and
  hammers at IV, hammers, poleaxes or mauls at V and VI): slower, worse at parrying, the answer to plate.
- **Pace of the fight:** a soldier takes a breath between blows, shorter the better his Arms (about 1.7 s for a raw man,
  1 s for the best), and keeps his guard up meanwhile. An equal melee lasts a minute or more.
- **A higher tier is always better.** An upgrade that keeps its weapon never loses health, damage, armour or block and gains in
  at least two; every upgrade beats the troop it came from in a fight, and a tier VI company beats twice as many tier III men.
- **Attack styles (tiers IV-VI):** the best troops land their blows in their own way, on their own (nothing to press). Dane axes
  **crush** (overhead, past the guard, staggering); greatswords **sweep** into the man beside; longsword-and-shield men
  **riposte** at once after a block; other shield men **bash** every third blow; pikes **thrust through** to the second rank;
  spears **hold off** men rushing in; lances **ride down** a man and trample the next; mounted swords **cut and wheel**;
  longbows' long shots **plunge** past front shields; bows **loose quickly**; crossbows **punch** men back at close range and can
  bring a horse down. Tier V and VI do it harder than tier IV. The upgrade cards show each troop's style.
- **Passive traits (tiers IV-VI):** each also carries traits from its kind: Unshakeable, Iron skin, Tireless, Locked shields,
  Set spears, Fearsome, Steady aim, Pavise, Swift, Heavy charge, Sure-footed. Tier IV has its first trait in part, tier V the
  first in full and the second in part, tier VI both in full. A culture's tier VI troops add its signature where it fits:
  Northern **Battle fury** (the fewer, the fiercer), Azure **Testudo** (halted under arrows, shields all round), Crimson
  **Headsmen** (double against officers), Southern **Whirlwind** (every blow sweeps), Steppe **Ghost riders** (steady shots
  from the gallop), League **Paid in full** (no running while the day is not lost), the Order's **Zeal** (heartens every
  company of their side within 20 m). Hover an upgrade card to read them. Auto-resolve counts styles
  and traits too (`TraitWeight` in `Data/campaign.json`).
- **Knight order troops** have their own traits instead. Each order has one power at tiers IV and V, and another only its
  tier VI men carry. **Pyre:** wounds keep burning and the undead take double; VI, enemy companies near them lose heart.
  **Wolfsworn:** hit monsters far harder and never fear them; VI, their first blows on a company make it waver. **Far Wing:**
  shoot as steadily riding as standing, and further; VI, a company they hit is easier for every archer to wound. **Pearl
  Company:** do not run until their side has lost half its men; VI, arrows barely hurt them or neighbours, and none break.
- **Mages are super units:** rare, costly, and few. Mages are individuals: a **circle** is one to three of them, whatever the army
  scale, each with three times a man's health and a high price (apprentices 400 crowns, full mages 750 to 1350). Each mage
  in the circle makes its spells stronger (1: 70%, 2: 85%, 3: 100%) and deepens its Will (60%, 80%, 100%). You can keep **one circle** only, and it
  cannot be split. No recruit is ever drilled into a mage: a town with a chapel, or a shrine or hermit near it, has a circle to
  hire about one week in six. Only great lords (army level 5 up, one in five) bring a circle.
  Acolytes (tier II) become one of seven culture mage lines at tier IV (chaplains, lectors, rune
  singers, drummers, star readers, hedge witches, apothecaries), rising to tier VI. Each tier knows one more of its people's spells. There are eighteen, in three kinds. **White:** Mend (the lately fallen get
  up), Ward (a dome arrows strike), Unweave (breaks a spell being gathered), Rouse (fleeing men turn back), Sunburst (blinds
  and staggers), Hallow (ground that steadies your men and burns the dead). **Wild:** Fire (dry ground only), Lightning (men
  flung down), Gale (ranks knocked over), Heave (the ground splits and stays broken), Fog (hides a company), Hail (men
  crouch and crawl). **Black:** Dread (men back away), Mire (feet sink, a charge founders), Frenzy (they strike their own),
  Rot (shields and iron crumble), Leech (their life into yours), Raise (the fallen fight for you). Mages cast on their own
  when a spell fits. Each cast gathers for a second or more first, so you can move away. A mage company has **Will**: it refills over time, faster when they stand still, and
  dead casters lower it. Enemy veteran horse and elite bows hunt mages first.
  **You can direct them:** in command view select the circle (or a company a companion leads) and press P to pick a spell,
  then click the ground to cast it there. The order rides out like any other, and costs 5 more Will. X makes casters
  hold their spells for your word (and press X again to let them cast at will). Craft (not faith) raises the **Omen**; from 12, dark omens follow;
  from 20 the dead rise sooner and in greater numbers; from 30 a third of the villages bar their gates to you. A priest or
  a faith circle can **Cleanse** in a town (100 crowns): the Omen falls by 10. Fog hides a company (it is seen only
  within 25 m), and a Ward breaks any enemy attack or curse cast inside it. **Black magic** draws twice as much from the
  Tide, and lords of Tarn, Brevon and Qadir think worse of you for each black spell your side casts.
  **The spellbook:** on the circle's roll (P, then its roll) choose which spells it prepares for the next battle (as many as
  its tier knows), and teach it up to two more of its tradition: a priest (faith) or cunning one (craft) among your
  companions, a shrine, standing stones or a hermit can teach, for 150 crowns, then 300. The encounter panel names the
  prepared spells and any the weather makes useless. The circle has a **master**, a named man (Father of the Circle or
  Stormcaller) who rises with battles: more Will, a cheaper cast at rank 3. If he falls the circle is
  leaderless for ten days, until another rises.
- **Companions' callings:** each companion is a Sword, Shield, Banner, Bow, Lance, Priest or Cunning one. He gains levels
  (to 10) in battles his company fights, a talent each level and a second ability at 5, and he uses his abilities on his own,
  like mages. Companions like or dislike what you do, quarrel, swear brotherhood, have a story to settle, take a student, and
  may leave you. Champions are rare: only a great lord (tier 4 up, one in three) brings one, or the lord a companion who left you
  now serves.
- **Blessings and rites:** a shrine visit, a feast in a tavern (TAVERN tab) or a camp rite (party screen: bless, poultices,
  read the bones, call rain, consecrate or bind a well, blight an enemy province's harvest, calm the dead of a province for a
  month; needs a Priest or Cunning companion or mages) give buffs that go into your next battles. Hunger
  hurts. A relic found in a ruin blesses three battles; a shrine fills it again. Chips above the captain's panel show them.
- **Wells:** shrines, springs and hermits' cells are wells of the faith; standing stones, ruins and old battlefields wells of
  the craft, each faint, steady or strong (the realm map, M, shows them). Towns where a well reaches hire out circles of mages,
  seasoned ones near a strong well. At a well in your realm a priest can **consecrate** it (120 crowns) or a cunning one
  **bind** it (Omen +5): it turns to that tradition and grows a step. The encounter panel names a well that reaches the field.
- **The Tide:** every battle holds a pool of power set by the well that reaches its field (none, faint, steady or strong),
  shown as a thin violet bar under the balance bar while anyone can cast. Both sides' mages draw on it as they spend Will
  (a spell of the well's own tradition draws half), and it fills back over two minutes. With it run dry the enemy's mages
  wait; yours, at your order, **overreach**: twice the Will, and a one-in-three chance the
  working lashes back and strikes a caster down (the spell fan warns you). Casting first can leave the enemy nothing.
- **The tree:** 349 troops (and the captain, plus 49 wild kinds outside the trees) across 6 tiers (I–VI) with multiple branching and cross-linking lines for Crown/Compact/Emirates/League/Order (`levies`) and Northmarch/Khaganate (`clansmen`) across heavy shield infantry, greatswords/executioners, sergeants, northern huscarls/berserkers/hearthguard, pikes/halberdiers/glaives, longbows/rangers/crossbows/arbalests, and shock knights/cataphracts/reaver cavalry/horse archers/dragoons; javelin men and slingers throw (few shots, short range, hard hits).
- **Armies:** a battle takes two `ArmySpec`s, which are lists of `Company(troop, count, role)`. This is what the campaign map
  will hand over. Companies deploy by role (infantry front, archers behind, spears left, horse right; several companies of a
  role stand side by side), and the enemy general commands any mix.
- Until the campaign exists, each **new battle** rolls an army level (1-4) per side, and each line lands one tier up or down at random,
  as if companies had been upgraded unevenly. Elite companies are smaller. Override with `IRONFIELD_LEVELS=4,2`.
  The enemy's host is only 5% larger than yours at the same level, so a battle is won by what you do, not by the roster.
- Better troops look better (see the tier table in `docs/DESIGN.md`), and unit cards show the tier numeral.

## Design: terrain and the 3D world

The world is 3D; only the units (and horses) are 2D sprite puppets.
- **Terrain** (`Terrain.cs`, part of the headless sim): a 512 m heightmap on a 2.5 m grid for a battlefield, and a much larger one
  for the campaign map (+-448 m on a coarser 4 m grid; the grid size is per-instance, and the mesh switches to 32-bit indices past
  65k vertices). Gentle value-noise rolls (calmer in the middle),
  3-5 random hills, a rim of high ground framing the valley, and a dirt road winding between the armies. It is seeded per battle.
  `Height()` interpolates on the same triangles the mesh draws, so units stand exactly on the ground you see.
- **It matters in the fight:** uphill is slower and downhill quicker (`Battle.SlopeFactor`; a horse feels it more than a man);
  striking from higher ground deals up to +15% on a smooth curve, and +10% more for running downhill into the blow (the hit text
  says HIGH GROUND); archers above their mark reach up to a quarter further. Arrows fly from and land on the real ground.
- **Kinds of ground** (`TerrainGround.cs`, rules in `Data/ground.json`): every 2.5 m of the field is grass, road, wood, a ford,
  deep water and so on. The ground sets the pace (a wood halves a horse; a road is quick), tires men (mud and climbs, worse in
  heavy armour), and blunts a charge. In a wood or deep water men cannot keep the ranks: no braced spears and no locked shields,
  and pikes lose part of their length among the trees. A horse galloping over stones, scrub or mud may stumble.
  Companies open their ranks where the ground is bad.
- **Fields with a shape** (`TerrainLayouts.cs`): each kind of ground has layouts the seed picks from: an open field, a ridge in front
  of one army, a knoll on each wing, broken stony ground, a fen, a river line (with a bridge where the road crosses), a big wood on
  one wing, a clearing ringed by woods, a village between the lines, hedgerows, a pass between high sides.
- **Hedges, fences and bridges** (`TerrainFeatures.cs`) are lines men cannot walk through; they go round by the gaps.
- **Sight and cover** (`BattleSight.cs`): a crest hides what is behind it, and men in a wood are seen only from within 25 m or
  when they shoot. Archers shoot only at companies their side has seen, and an enemy you have not seen is not drawn: its flag
  stays where you last saw it. A hidden company found close to the enemy is an ambush and shakes the men it falls on.
  Low arrows are caught by woods, crops and houses, and a hedge stops flat shots; arrows dropping steeply still land behind it.
- **An enemy that reads the ground** (`BattleGround.cs`): a side that starts on clearly higher ground, or in a wood or village
  facing open ground, holds there and lets you come up to it. It waits about a minute (less for an aggressive realm or brigands),
  or until it is bled by arrows, then comes down. It never sends its line into deep water (it goes for the ford or bridge), its
  horse picks targets on firm, level ground, and it rides round the outside of a wood on a flank. Its foot may lie in wait in a
  wood near its line.
- **Reading the ground yourself:** in command view, hover the field to see what the ground does ("WOOD. COVER FROM ARROWS.
  HORSE SLOWED. NO FORMATION."). **M** opens the ground map: every kind of ground in its own colour, with 2 m height lines,
  hedges and houses. It is open while you deploy. Drawing an order warns you of bad ground: horse into a wood or mud, a climb,
  or deep water on the way. Enemy flags you can no longer see are faded.
- **Stakes:** longbowmen (the longbow line) plant a row of sharpened stakes in front of their line with **K**. A company does
  it once, while holding with no enemy within 30 m. Horse cannot cross stakes from the front, where the points face;
  riders coming from behind (your own horse riding back through the line) trample a run flat, and it stops no one after.
  Men on foot slip between them either way. The enemy's
  longbowmen plant them too when you have horse.
- **Folding companies:** select two or more companies of the same kind (foot, horse or archers) and press **,** (FOLD IN). The
  fullest takes in the others: their standing men walk over and fill its ranks from behind. The company folding in must have
  lost men, must not be at blows, and must be within 120 m; allies' companies, mage
  circles and a company a companion leads (it can only take men in) cannot fold. After the battle each man still counts
  for the company he started in.
- **Relieve and split:** select a tired company in the line and a fresh one near it (within 60 m) and press **.** (RELIEVE):
  the fresh company marches onto the tired one's line, and when it is close behind, the tired men break off and walk back
  to where the fresh ones stood (foot only). **/** (SPLIT) turns a company of ten or more into two halves side by side;
  FOLD IN joins them again, and after the battle both halves count as the one company.
- **Two attack orders:** ENGAGE (**C**, or a click on an enemy) attacks and keeps the formation if the men are drilled
  enough to (rabble still go in as a crowd). FULL CHARGE (**;**, or **Shift** with ENGAGE or the click) does not keep the line:
  every man runs at the foe on his own, no dressing the ranks and no re-forming on the way. It lands sooner but ragged,
  and ends when you give the company another order. Both sit on the order deck, the field bar and the order ring.
  An ENGAGE aimed at one company by several of yours spreads out: the nearest take it until they outnumber it, and the
  rest each take the enemy company in front of them, so your line meets theirs. FULL CHARGE sends them all at the one.
- **Queued and standing orders:** hold **Shift** while giving a move order and it waits until the company's last
  order is done (it stands formed where it was sent, or the company it attacked broke); the card shows **+N** orders queued.
  **=** cycles a standing order on the selected companies, kept until you change it: *charge when they close* (hold, then
  charge whoever comes within 25 m), *fall back when worn* (under half strength or shaken, walk 30 m out of the fight),
  *skirmish* (bows keep 35 m from foot and horse coming at them) and *do not chase* (hold once the company it fought breaks).
- **Battle speed:** **[** and **]** run the battle at half, normal, double or triple speed. While paused you can give every
  order; they go out when the battle runs on.
- **Alerts and the enemy glass:** under the event feed, short alerts say what needs you (a company wavering, breaking,
  hit in the flank, tiring, badly worn, out of arrows; enemy horse at a flank). In the
  command view click one to look there and pick the company. Settings can pause the battle on the worst of them.
  Hovering an enemy company shows what your side can tell: about how many, how steady, its attack and traits; one not
  seen of late shows "?" men.
- **Control groups and remembered deployment:** Ctrl and a number keeps the selected companies as a group; the number
  picks them again, twice quickly looks at them. In the campaign your groups carry on to the next battle, and each
  company starts where it stood when your last battle began (the deployment banner switches between that and the usual array).
- **Perks on the ground:** Pathfinder (woods, scrub and marsh slow your men half as much), Tactician (your side sees a quarter
  further and further into woods), Ambusher (your ambushes shake the enemy more).
- **The campaign picks the field** (`Campaign/Ground.cs`): where you meet decides the ground. A road over a river gives a river
  line with its bridge, a village a fight among its houses, a ridge a crest or a pass. Rain soaks each province day by day (the
  fens most, the steppe least) and a wet field has mud on its low ground; winter fields lie bare. The side that was set upon,
  or has the better scouts (horse, the Tactician perk), chooses where to stand: it gets the crest. The encounter panel says so
  ("YOU HOLD THE HIGH GROUND."). Auto-resolve counts it too, and horse is worth less on wet or wooded ground.
- **Pathing** (`BattlePath.cs`): companies find their own way round: sent over a river they make for the ford or bridge, and sent at a hedge they file
  through its gaps. On open ground they march straight. While you draw an order whose way is barred, a dotted gold line shows the way they will take.
- **Hearing the ground:** men splash through fords, squelch in mud and rustle through woods, and a bridge rings hollow under
  them; horses throw up dust on dry ground and mud on wet, and leaves fall where men push through a wood.
- **Foliage** (placed by `Terrain`, built into meshes by `World.cs`): woods of broadleaf trees or pines, two of them flanking the field,
  lone trees, bushes along wood edges, rocks and boulders, and ~14,000 3D grass tufts with a few flowers. All low-poly, flat-shaded and lit by one sun.
  Tree trunks and boulders are **solid**: units are pushed out of them and a horse that rides into one pulls up hard.
  The deployment ground (`Terrain.Core`) is kept clear of anything solid.
- **Sky:** a gradient dome with sun and drifting clouds, lit by the hour and weather (`Sky.cs`); fog fades the world into the horizon colour.

## Shaders

The renderer runs on custom GLSL shaders (`Shaders/*.glsl`), turned into MonoGame effects **at runtime** by `GlslEffect.cs`.
MonoGame's own effect compiler (MGFXC) needs Wine on Linux and macOS. But an OpenGL compiled effect (MGFX, profile 0) simply carries GLSL text,
so `GlslEffect` writes that binary itself (layout as read by MonoGame 3.8.6's `Effect`/`Shader`).
The backend is **DesktopGL4** (`MonoGame.Framework.Native` plus a runtime package per OS): a core OpenGL context, 4.1 falling back to 3.1.
It finds things by fixed names, which `GlslEffect` maps with `#define`s: vertex inputs `vs_v<n>` (in the attribute list's order),
textures `ps_s<slot>`, the parameter array `vs_uniforms_vec4`/`ps_uniforms_vec4`. It also picks draw buffers by finding
`gl_FragColor`/`gl_FragData[n]` in the shader text, so the builder renames the outputs to `mg_out[n]` and leaves the old names in a comment.
The rules for a shader file:
- One file for both stages. The builder prepends `#version 140` (with `attribute`, `varying` and `texture2D` mapped to their new
  names), then `#define VERTEX` or `#define FRAGMENT`, the technique's own
  defines (e.g. `FOLIAGE`, `SHADOW`), one `uniform vec4 U[n]` holding all parameters, and a `#define` per parameter
  (matrices become `mat4(...)` columns, so write `pos * ViewProj` like HLSL). A vertex stage may sample a texture the fragment stage also declares.
- Write fragment outputs only as `gl_FragColor` or `gl_FragData[n]` with a literal `n` (0 or 1).
- Vertex shaders end with `FIXUP_POSITION` (MonoGame's GL `posFixup` y-flip for render targets, and D3D 0..1 depth to GL clip).
- Anything sampled from a render target is upside down on GL, so use `uv.y = 0.5 - 0.5 * ndc.y`.
- Parameters are set by name from C# (`effect.Parameters["SunDir"].SetValue(...)`). Sampler states travel with the effect.

The pipeline (`Shading.cs`, driven from `BattleScreen.DrawShaded` and `MapScreen`):
1. **Sun shadow cascades:** three 2048² maps side by side in one 6144×2048 R32F target. Orthographic sun cameras are aimed at
   what you look at; the middle one covers 65 m in the field (more as the command camera zooms out), the near one 0.4 of that,
   the far one 2.8 times it (`Shading.CascadeScale`). `ShadowAt` takes the finest cascade covering a point. Each is snapped to
   its texels so shadows do not shimmer. Casters are built once and drawn once per cascade (`Shading.ForEachCascade`), so the
   shadow pass costs about three times the draws it did with one map. Units are rebuilt as puppets **facing the sun** for
   this pass, so a horse's shadow has legs.
2. **Scene into an off-screen target:** the sky (gradient, sun disc and glow, drifting fbm clouds), terrain and foliage (per-pixel
   sun and hemispheric sky light, 3x3 PCF shadows, wind on grass and leaves, backlit leaves glow, distance and height fog), contact blobs,
   then the fighters. The 3D path draws the land depth again with the same foliage cuts, adds the men and their outlines
   with depth, then draws arrows, dust and markers. Banners catch light on both sides and retain their colours in backlight.
3. **Glow** (`bloom.glsl`, `Shading.BuildGlow`; the BLOOM setting): the scene and the men's colour targets are half-float
   (HDR), so light over 1 survives. What is over the threshold is halved down five levels and added back up (a wide, soft
   glow), and smeared away from the sun's place on screen (light shafts that ridges, trees and men cut; `Shading.AimGlare`,
   skipped when glare is zero, weaker in rain and moonlight).
4. **Post:** FXAA (the game runs without MSAA), glow and shafts added, a grade that follows the hour and the weather
   (`Sky.Grade`: warm dawns, grey rain, blue nights), then exposure and a filmic curve (`Filmic` in post.glsl, an ACES fit;
   not a linear-light pipeline: colours are lit as authored and the curve shapes them), split toning and a vignette.

**Water** (the `vUV.y < -9.5` branch of `world.glsl`): wave normals from moving noise (rivers run theirs downstream), a body
colour from turquoise shallows to deep blue-green, a mirror of the sky, clouds and far bank (`SkyMirror` in common.glsl,
not a real reflection of the scene) weighted by Fresnel, a sun path with over-bright sparks that the glow picks up, foam,
surf, rain pocks and winter ice. Water stays anchored as the wind moves vegetation. The campaign map uses finer triangles
in the shallows, and the channel meets the sea with a small overlap. **Haze** (`Fog` in common.glsl): blue away from the sun, gold toward it.
The levels to tune are `Looks.cs` (sun, ambient, palette), the sun and sky colours in `Sky.cs`, and exposure, glow and shaft
strength in `Shading.PostToScreen` (`Glare`).

**Night:** the sky, haze and key light go all the way to moonlight (`Sky.Set`), also where a night floor keeps the land
bright; the floor only keeps brightness. The moon hangs 16° up over the far side of the field, with stars, a pale star band,
silver-edged clouds, mist, a road of glints on water and shafts. In battle some men carry torches
(`BattleScreen.Torches.cs`): one man in twelve of each company, chosen once, so a torch stays with him. Every carrier shows
a flame (larger far off, so it still reads); eight warm lights (`Lamp0..7`, `LampLight` in common.glsl) go to carriers near
what the eye looks at, at least 11 m apart; none by day, in rain or on Low. Standards fly with the wind and behind a moving
bearer, never toward the camera, and grow up to 1.8 times far off. On dry nights out of winter, fireflies swarm in battle and
on the map (`Fireflies.cs`); the swarms nearest the view are small lights (`Fly0..11`: twelve on High, six on Medium, none on
Low). All of it is drawing only: it does not change what anyone sees.

The world shader also adds near ground detail, trampled earth where men have fought (a trample texture fed from the battle),
puddles and a wet sheen in rain, snow in winter, drifting cloud shadows (on the men too) and rippling rivers.

If a driver rejects the GLSL, the game logs it and **falls back to the fixed-function path** (Low) instead of failing.

## Design: interface

- Command view: **unit cards** along the top (portrait made from the unit's own sprites, count, strength and morale bars, order tag,
  state under it: WAVERING / ROUTING / FLANKED), the **minimap** top right (enemy at the top, camera wedge), the event feed under
  the cards; along the bottom the captain's plate, the plate with pause, speeds, **balance of power** and clock, and the order deck.
- Field view, the other way round: the balance bar and the battle's speed at the top, your vitals bottom left and the arms that
  listen bottom right.
- Field view: directional crosshair chevrons, damage text (speed bonus, flank, rear, high ground, parry), context prompts.
- Command view: squad **banners** with morale bars, the order deck, the captain's plate, box select, formation preview, attack lines.
- Overlays: order ring and captain's ring (fight view), F1 controls, Esc menu, and a result screen with both armies' losses.
- In a big battle flags stack and shrink instead of piling up, the chosen flag comes to the front, and wavering and routed
  companies' flags show it.
- The interface moves, a little: bars slide and leave a pale strip for what was just lost, hovers fade, tabs slide their mark,
  tooltips wait a quarter second, modals rise out of the dark, and spoils count up (`Ui.Anim`; rules in `docs/DESIGN.md` section 5).

## Design: motion and feel

The visuals pass (`docs/archive/VISUALS.md`) changed nothing in the simulation: replays and the self-test numbers are the same.
- **Men move like men** (`Puppet.PoseOf`): windups ease in and hold, strikes overshoot, arms swing on the march, a standing
  line breathes, men flinch and stagger when hit, routers drop their weapons, winners cheer, and archers nock, draw and loose.
  The dead fall away from the blow that killed them. Horses walk, trot and gallop by speed; banners ripple.
- **Blows land** (`BattleScreen.Effects.cs`): the camera kicks on your hits and shakes under a charge, a 45 ms hit pause
  marks a heavy blow, the ground keeps blood, hoof prints and churned earth, and a banner topples when its bearer falls.
  **Camera shake** (off / soft / full) and **hit pause** are in Settings.
- **Big moments** (`ScreenHost.Fade`): screens fade through black, a battle opens with a sweep over the field and its name on a
  plate, ends with a closing beat before the result, and career steps sound a horn. The title scene and event pictures move.
- **The map lives:** chimneys smoke, marching parties raise dust, trees are scaled below the towns, nights are lighter, and
  labels stay on screen. Each name tag hangs a banner: the party's own arms (bandits and monsters their rag), a place its
  holder's, a skirmish one a side. It is drawn at screen resolution, however coarse the world is.
- **Quality** gates the cost: Low turns off ground marks, hit pause, arrow streaks and the shader effects.

## Design: command and scale

- **You command companies, not officers:** a company cap of ten is few enough to order one by one, so there is no layer of
  sergeants or divisions between you and your men (removed December 2026). What your best men give you is a skill for the
  company you post them to.
- **The AI general** lays a big army out in wings on fixed posts (horse on the wings, foot on the front, bows skirmishing,
  spare foot in reserve) under leaders whose skill follows the army's quality, and picks their stances by the fight: the
  front goes in when the lines close or it has waited long enough for its temper, the wings swing round once the line is at
  blows, the reserve plugs the line. Killing an enemy wing's leader leaves it keeping its last stance until another man
  takes over.
- **Scale:** men near the enemy think every tick, others every 2nd or 4th tick, so 3,000 men cost about 3.6 ms a tick
  (`--bench`). Far men are drawn with fewer parts, and the roar of a big melee rises with the men in contact.

## Design: drill, ranks and company wits (docs/archive/MELEE.md)

- **Companies fight from their ranks.** Two companies meet as two lines: the front rank fights, the men behind wait and step into
  a gap when a man falls. A charge closes as a body, and at blows a line holds where it stands.
- **Drill by tier:** every company has a grade, shown on its card (RAB / TRN / VET / ELT), its tooltip and the muster roll.
  Tier I troops are Rabble, II-III Trained, IV-V Veteran, VI Elite; cohesion (up to +0.1), named men and a companion at its head
  raise it.
- **What each tier can do** (docs/post-demo/TIERS.md): levies hold, charge, follow, open their ranks and brace their spears against
  horse, but cannot lock shields; tier II forms the shield wall and rallies once after breaking (levies never come back); tier III
  can relieve the line and be split; tier IV forms square and wedge; tier V shrugs off monsters' fear and rallies twice; a tier VI
  man steadies the men around him. A formation a company has not learned is greyed on the order deck with the tier it needs.
- **Wages by tier:** a man's weekly wage grows much slower than his price (`WageCurve` 0.45, `WageAnchor` 19 in
  campaign.json): a tier VI man is kept for about 3.5 levies' wages, so at the same wage bill a better company wins.
- **Promotion cost:** into tier II costs XP only; into tier III 60% of the price difference (`PromoteRateT2`/`T3`); higher
  tiers the full difference. A horse is always paid for.
- **Order:** a long run, a melee (for rabble), losses, a flank attack and bad ground shake a company's ranks; under 40 % they break
  (card: RANKS BROKEN) and its men fight each for himself, blocking worse and striking at 0.7. Drilled men re-form, even at
  blows; your banner near makes it half as quick again.
- **Rabble:** levies near the enemy may break ranks and charge without orders, yours too, unless your banner is
  near. Rabble chase the broken.
- **Wits by grade:** Trained companies wheel to face a flank attack and re-form after a win. Veterans also take a foe your other
  company is fighting in the flank, bend their ends round a narrower line, step back to re-form when broken and rotate tired
  men; veteran horse rally behind your line and charge again together, veteran bows fall back behind your foot and hold their
  shot at a melee. Elites also go round in a pincer, pick the decisive target and roll up the line. Select a company to see
  its plan as a dashed hook on the ground.
- Hold means hold: a company you hold only wheels to face a threat (and bows step back behind the foot); everything else
  happens on a charge.

## Design: Total War morale and flanks

- **Flanks and rear:** blows from the side deal x1.2, from behind x1.5, and only frontal blows can be blocked. A man fighting
  one foe sees a second only straight ahead: blows from the side of his eye count as flank blows.
  Each flank/rear hit adds to the squad's `Pressure`, which drains morale until it decays (HUD: FLANKED).
- **Fear:** horsemen galloping straight at an unbraced footman drain his morale. Nearby routing friends drain it too (rout spreads),
  and so does an army that has lost over half its men.
- HUD unit cards show STEADY / FLANKED / WAVERING (morale under 30) / ROUTING, and RANKS BROKEN / RE-FORMING.

## Architecture

For a detailed developer guide (how each system works, data formats, worked examples) see `docs/DEVELOPING.md`.

| File | Role |
|---|---|
| `Battle.cs` | Headless simulation: setup, deployment, the tick, reinforcements, result and win check. No graphics. Split by area into `BattleAI.cs` (unit AI, cavalry, the AI general), `BattleCombat.cs` (strikes, hits, kills, arrows, braces, lances), `BattleMove.cs` (movement, collisions), `BattleMorale.cs`, `BattlePlayer.cs` (your own unit). |
| `Squad.cs` | Squad orders (Hold/Follow/Charge, optional attack `Target`), formation slots (anchor = centre of the front rank), flank `Pressure`. |
| `Units.cs` | `UnitType` (a troop from the data), `Look`, `Mount`, the `Unit` state (incl. heading/speed when mounted), loose and dead horses. |
| `Troops.cs` | Loads and validates `Data/troops.json` (troops, upgrade trees, mounts); `ArmySpec`/`Company`; `Armies` builds armies by level. |
| `Factions.cs` | Loads and validates `Data/factions.json`: the seven realms (name, palette, culture, home on the map, the troop each role fields per tier), the cultures (each one's village recruit, kin, town flavour) and the opening wars and truces. |
| `Style.cs` | Design tokens: side heraldry, materials, horse coats, sprite light and density, UI colours, grid, type scale. |
| `Terrain.cs` | Headless heightmap (noise, hills, rim, road), foliage placement and solid obstacles; `TerrainGround.cs` the ground layer (kinds of ground and their rules). |
| `ScreenHost.cs` | The MonoGame `Game`: shared art, audio and settings; switches between `TitleScreen`, `MapScreen` and `BattleScreen`, with the `SettingsScreen` overlay. |
| `BattleScreen.cs` | A battle on screen: setup and the per-frame update; `BattleScreen.Controls.cs` (input, the blended third-person/command camera, terrain picking), `.Orders.cs` (squad orders), `.Draw.cs` (render passes, particles, rain), `.Shots.cs` (staged screenshots). |
| `BattleSiege.cs` | Assaults: deploying defenders on the wall, routing men through ladders and the gate (`Via`), the wall barrier, battering, siege generals. |
| `BattleCaptain.cs` | Captain combat (bash, weapon swap, calling a horse), fatigue, supply wagons, AI reserve and retreat helpers. |
| `BattleGrid.cs` | The spatial grid: near-neighbour queries for separation, targeting, morale and arrows. |
| `Replay.cs` | Battle recording and exact playback (`--replay`). `GpuReport.cs`: `--gpu-report`. `Sky.cs`: light by hour and weather. |
| `World.cs` | 3D world: terrain mesh, procedural low-poly foliage and grass (tagged with wind sway and leafiness), sky dome, minimap image; shaded and fixed-function draw paths. |
| `Campaign/` | The headless campaign: `CampaignState` (save data and its version check, RNG, balance, names), `WorldMap` (generation, rivers, terrain, settlements), `Rules` (companies, stacks, places, auto-resolve, battle bridge), `Companies` (stacks, promotion by the man, honours, ledger), `Campaign` (time, movement, encounters, the hourly/daily/weekly ticks), `CampaignBattle` (preparing and applying battles), `CampaignActions` (your actions in towns), `CampaignAI` (lords, bandits, realms), `CampaignWar` (prisoners, officers, seasons and food, contracts), `CampaignSiege` (garrisons, sieges, capture, fiefs), `CampaignProgression` (the next step), `Career` (ranks, fealty, the council, founding a realm, winning and losing), `Characters` (lords, companions, opinion and memories), `Skills` (the captain's skill tree and perks), `Pilot` (a scripted stand-in captain for headless pacing runs). |
| `MapScreen.cs` | The campaign map: 3D world, banner-bearer parties, input. Panels in `MapScreen.Hud.cs` (always-on map HUD), `.Settlement.cs` (one method per tab), `.Party.cs` (party, characters, skills, upgrade), `.Realm.cs`, `.Dialogs.cs` (encounter, siege, results, events, menu). `Ui.cs`: the immediate-mode panel kit. |
| `BattleTypes.cs` | `BattleOptions` (perks, gear, wounds, palettes, ground, size cap), `BattleResult` / `CompanyResult` for the campaign. |
| `Shading.cs` | The shader pipeline: effects, sun shadow map, scene target, post pass, light and grade values, quality levels. |
| `GlslEffect.cs` | Builds MonoGame effects from GLSL at runtime (writes the DesktopGL MGFX format), no shader compiler needed. |
| `Shaders/` | `world.glsl` (terrain, foliage), `sprite.glsl` (units), `sky.glsl`, `post.glsl`, `common.glsl` (shadow and fog helpers). |
| `Hud.cs` | The whole 2D interface, its layout and hit-testing (cards, buttons, minimap clicks, menus). |
| `Controls.cs` | Rebindable actions, defaults, `controls.json` loading and key names for the HUD. |
| `Puppet.cs` | Draws each unit as a puppet of part sprites on a 3D skeleton, with continuous poses from its action state; horses too. |
| `Painter.cs` | The sprite painter: materials (hue-shifted 5-tone ramps + surface patterns), lit shapes, selective outline. |
| `SpriteSheet.cs` | The pipeline: paints every unit and horse part for every look, view and side; the sheet loads the baked PNGs (`SpriteBake.cs`, `Png.cs`) and packs a 1024x1024 atlas (headless). |
| `Art.cs` | Uploads the atlas; blob shadow; white pixel. `PixelFont.cs`: the 5x7 HUD font. |
| `SelfTest.cs` | `--selftest` runner and helpers; the tests are in `Tests/` (`BattleTests`, `CampaignTests`, `CareerTests`). `tools/check.sh` runs build + rules + self-test. |

Ground positions are `Vector2` (X = world X, Y = world Z).

### Puppet sprites (how units are drawn)

Each unit is about 15 painted pixel-art sprites placed on a 3D skeleton (unit space: +X right hand, +Y up, +Z facing, metres; 1 sprite px = 0.03 m),
dressed from its troop's `Look` (`torso.mail.f`, `helm.greathelm.s`, `shield.heater`, ...):
- **Billboards** (head, helm/hood, torso, hands, boots, plume, cape, quiver) always face the camera. View parts swap between `.f`/`.s`/`.b`
  sprites by the angle between the unit's facing and the camera; side sprites face right and are mirrored.
  Layered parts get a small toward-camera `bias` (the helm sits over the head) so they never z-fight.
  A helm is placed by its brow, not its top: `Puppet.HelmTop` names each helm's brow row (the rim over the forehead, below
  any cone or spike), which lands just above the eyes. A new helm with a tall crown needs its row there, or its rim falls on the face.
- **Axial** parts (legs, sleeves, sword, spear, bow, arrow) stretch between two joints and turn about that axis to face the camera.
- **Planes** (shields) are fixed world quads, so a shield really swings between the front and the side.
- **Long** parts (horse body, neck, head) span two joints like axial parts but keep their top edge up, so the saddle never flips under the belly.
  Small billboard caps (chest, rump, face) fill in the horse when it is seen end-on.
- **Riders** sit `Puppet.Saddle` metres up. The horse is drawn along `Unit.Heading` and the rider along `Unit.Facing`, so a rider can look and strike sideways.
- **Swing poses** are keyed per `AttackDir`: each key pose is (arm angle, weapon pitch, swing-plane yaw), so side cuts sweep across the body.
- **Corpses** lay the parts flat on the ground.

Poses are continuous: `Puppet.PoseOf` blends the key poses (idle/raise/strike, as arm angle plus weapon pitch) by action progress,
and the walk swing follows the stride. `Unit.ViewFacing` eases toward `Facing`, so turning sweeps smoothly.
Everything is one draw call (`AlphaTestEffect`, so no sorting) plus blob shadows and lines for arrows and markers.
Horse coat parts are neutral grey (`/n`) and tinted per horse; saddle cloths and caparisons are drawn over them in the side's colours.
For hand-made art later, put PNGs into the atlas under the same keys (`part.variant.view/palette`); the puppet does not care who painted them.

## Decisions / gotchas

- **Camera history:** the first build was third person, then a fixed world angle; the user then chose **third person for combat plus a free
  command camera**, with smooth blending between the views. The current code is the third/free version.
- **Sprite history:** side-only frames came first, then 16-direction box models pre-rendered at startup. These were replaced at the user's request by
  **puppets made of per-part pixel-art sprites** (the current version).
- Mouse look warps the cursor to the window centre (`Mouse.SetPosition`). If a platform refuses warps, switch to SDL relative mouse mode.
- Battle sim stays free of MonoGame graphics, so it runs headless in tests. Keep it that way (terrain and foliage placement included).
- The game asks for the `HiDef` profile (big static meshes, float render targets). Multisampling is off: asking for it made context creation fail on
  Mesa/Xvfb, so FXAA in the post pass smooths the edges instead.
- In field view, friendly soldiers within 6 m of the camera are not drawn, so your own ranks never fill the lens.
- `Battle.Empty` uses `Terrain.Flat()` (no hills, no trees), so mechanic tests are not affected by the map.
- Team 0 = player side and squads 1-3 in `Squads` order. `Squad.Alive` is refreshed each tick by `UpdateSquad`.
- Separation, targeting, morale and arrows go through the spatial grid (`BattleGrid.cs`); a 400-man battle runs about 5× real time headless.
- Scaling a MonoGame `Color` by a float also scales its alpha: `Mat` forces opaque colours, so use `Color.Lerp` for tints.
- `AttackDir` is named from the attacker's side; the defender must block `Dirs.Mirror(swing)`. The HUD shows incoming blows already mirrored.
- Separation is mass-weighted (horse 6, man 1) with radii 1.0 / 0.375 m; horse-vs-footman overlaps are where trample `Impact` happens.
  A man in a formed rank weighs 20 times more against a horse, and `HoldHorseOff` (BattleGrid.cs) then puts any horse back out of
  such men, since riders pressing from behind would otherwise shove the front ones through; `Unit.BoggedUntil` caps a caught horse's pace.
- `Battle.Empty(seed)` builds a scenario field (two leaders far apart) for the self-test; `AddSquad`, `Hit` and `HitHorse` are reachable from it.
- With an idle player, the AI enemy (slightly larger than yours at the same level) can still win the self-test battles, because the balance
  assumes you fight and command. With both sides on the AI (`--balance`), armies of the same level should come out near even.

## Graphics: verified setups

`dotnet run -- --gpu-report` writes `gpu-report.txt` (driver, shader status, frames per second at each quality). Please send it with any
graphics bug. Verified so far:

| Setup | Shaders | High / Medium / Low |
|---|---|---|
| Linux, Mesa llvmpipe (software, Xvfb), .NET 10 | compile and run | 12 / 31 / 46 fps at 1280x720 |

Real GPUs (Windows NVIDIA, AMD and Intel; macOS; Linux Mesa hardware drivers) are not verified yet. If the shaders fail on a driver,
the game falls back to Low by itself.

## Next steps

Every plan in `docs/` is built: the roadmap, combat overhaul, creatures, side content, progression, world, terrain, legacy,
polish (Q1-Q7) and visuals (V1-V8). Each plan's "As built" section lists what was simplified. Next: play-testing and balance
(`--balance` CSVs), real-GPU reports, torch light at night, bridge models on the map, and the visuals left out (falling
horses, tab cross-fades, a blurred bloom).
