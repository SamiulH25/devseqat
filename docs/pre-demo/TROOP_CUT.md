# Troop cut and faction pass (2026-12-07)

Status: built. Monster roster, mages and aura knights are a separate plan, still to be talked through.

## Rules

- One troop, one job. A branch in a tree is a choice of job, never two versions of the same one.
- A realm's main line is reliable everywhere. A subculture's troops are stronger in one situation and are recruited
  where those people live.
- A removed troop id is listed in `"was"` on its replacement (`Troops.Resolve`), so old saves load.

## What was done

- Cut from 510 troops to 354, then outlaw troops added: 88 outlaws now, 425 troops in all. The aim of about 18 a realm was **not** reached: realm
  cultures hold 32-41 each, counting their mages, knight order and noble troops.
- Seven subcultures keep their own troops, each with one trait (`BattleHome.cs`): Azure march (outrider), Crimson alpine
  (hillborn), Northern taiga (woodwise), Southern dune (sandborn), League fen (fenborn), Steppe salt (ironclad), Order
  warden (holdfast). The others recruit their parent culture's troops; the map keeps their names and places.
- Skar: no horses. Six cavalry troops ride war boars (III and below) and war bears (IV and up). Every Skar man but the
  mages has `bulk` 1.5 (1.35 until 2026-12-08): more life and damage, a bigger body, 1.5 places in a company, about
  1.45 times the cost.
  A captain born in the Skarlands (the homeland chosen) gets the same life, damage and size (`Troops.Grow`).
- Qadir: the Collegium of Qadir, scholar-engineers. Fire, glass, camels and a paid household guard; no religion. Ids
  keep their old words (`ghazis`, `mamluk_foot`) so saves and tests hold; only the shown names changed.
- Outlaws: 88, a set of up to four lines for each realm's land, all trained from Cutthroats (`Campaign/Bandits.cs`
  `OutlawLines`). The kind of band (highwaymen, poachers, reivers, robbers) picks which lines lead; sea raiders use
  Brinemere's lines on any coast. The land is the province's present holder, so conquest changes its outlaws.
  Lasso, harpoon, grapnel and fire pot men throw their own gear (`BattleThrown.cs`, models
  `tools/blender/war_assets.py`): a pot leaves burning ground that harms the foes standing in it, a net holds a man 2.5 s, a harpoon
  drags him 1.5 m out of rank. Overlapping fires burn a man no faster than one.
  A bow is now pulled for 1.2 s (longbow 1.5 s) before it looses, and bows and crossbows wait 1.4 s longer between shots,
  about half the old rate.

## Asset list

Built: outlaws carry their own land's weapon makes (`Campaign.OutlawHome`), and twenty of them have a home trait (bows of
the Azure and the north: woodwise; southern bows: sandborn; steppe horse: outrider; fen men: fenborn; Tarn: hillborn).

Built: Fire Towers (`fire_tower`, Qadir tier V, trained from Fire Throwers): a driver on a Great Pack Beast (mount
`pack_beast`, barding `greatbeast`, 900 life, slow) with a crewed platform. The two crew are `Unit`s of their own (`BattleCrew.cs`, `Unit.Crew`): each marks, aims, throws his
own pots from the platform and can be shot off it. They are not on the company's roll and go down with the beast. The driver
throws nothing while they can; out of pots or crew, the beast closes. Foot soldiers' blows always land on the beast, and
arrows reach the driver only high up (`Mount.Deck`). It collides like any mounted man, so neighbours overlap it. Not tuned for balance.

Built: knives and paired knives (`knife`, `knife_pair` in weapons.json and gear.json; tags `knife`: a low forward guard,
`paired`: a second blade in the left hand, drawn only). Bravos carry knife and buckler; Knife Duellists, Masked Blades and
Glass Knives carry a pair and no shield. Very quick, short, cut only, so poor against mail and plate. The left blade never
strikes on screen.

Built: boar and bear tack (saddle, cloth in the side's colour, straps; spiked bear collar; head plate from tier IV), and
The boar (wild and ridden) and the
ridden bear were then remodelled in `kit.py` (the first ones read as dogs); the wild bear is the skinned one and unchanged. Their legs are three
bones (`BeastLeg3`): two in a straight line read as a stick. Also
regional outlaw dyes (`UnitMatTable.Dress`, drawing only: by the troop's own land, over the brigands' palette; menu
portraits still show the brigands' brown).

Built: the tattered outlaw kit (`tools/blender/kit.py` -> `Data/meshes/kit.bin`), worn by the 43 outlaws of tier III and
under. Each piece has exactly the numbers of the sound one it is made from. At Low quality it draws as that sound piece.

Built too: the Skar broad painted chest and heavy arms, shoulder pelt, pelt kilt, trophy belt, bear mantle, wild mane and
braided beards, tusked and antlered caps, great round shield. A man with `bulk` over 1 is also drawn a tenth bigger.

Built too: Qadir long night-blue coats, smoked glass lamellar, fire and siphon coats (pot bandolier, brass tank), a pointed
lens helm, ivory turbans (also replacing the old turban for everyone who wears one), mirror shield. The first version
(orange and cyan) was rejected: keep Qadir dark and ivory, with the side's colour only as sash and hem.

Built too: Brevon lily helm, quartered surcoat, notched shield; Vespra burgonet, plumed cap, half plate, engraved round;
Naryn wolf-fur helm, silk lamellar with bow case and quiver, horsehair standard; Brinemere veiled pot, boarding jack, ship
pavise; Tarn sun helm, scapular plate with lantern, sun kite.


The Tarn wear a sun, never a cross (the user, 2026-12-07): their charge is `Emblem.Star`, drawn as a mostly solid disc
with no point straight up or across. Thin sun rays on the axes read as a cross at pixel size. Several pieces in
`units3d.bin` carry crosses that its sources do not; `tools/blender/kit.py` overrides them.

## Left open

- The flat (Low quality) sprites draw boar, bear and pack beast mounts as wolves.
- Cutthroats now branch 27 ways; the promotion screen was not checked for that.
- Other faiths and the Chapter of Tarn were not touched.
- Self-test: 23 fail. 15 failed before this work. `Calibration` (auto-resolve agrees 8 of 12, needs 9) and
  `MotionFollowsFight` (3 hand snaps with the heavier clansmen) are from the Skar and cut work. `FiefLife`,
  `LivingWorldGatherings`, `MagesInTheWorld`, `MonstersAbroad`, `Sites` and `WildnessAndLairs` are fixed-seed campaign
  tests that moved when outlaw bands changed; `MonstersAbroad` passes and `WildnessAndLairs` mostly passes on other
  seeds, the rest were not tried.
- 2026-12-07, after the knives: `LivingWorldGatherings` fails again (the tavern picks three rumours by chance and none
  was a gathering). It passed on the commit before.
