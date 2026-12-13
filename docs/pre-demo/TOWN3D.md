# Settlement screens in 3D (town, castle, village)

A playtester asked for more detail in towns and castles. The painted street was replaced, one people at a time, by a 3D
scene drawn by the camp's renderer; all seven realm peoples are done (2026-12-08). This file is enough to continue the work with no earlier context.

## Status

| People (faction, culture) | Build in `LookOf` | State |
|---|---|---|
| The Skarlands (2, `northern`) | log | done |
| Brevon (0, `azure`) | timber | done |
| Vespra (1, `crimson`) | timber | done |
| Qadir (3, `southern`) | white | done |
| Naryn, the steppe (4, `steppe`) | tent | done |
| The league (5, `league`) | timber | done |
| The order (6, `order`) | timber | done |

A people without a kit keeps its painted street (`MapScreen.Street*.cs`). Read that people's street file, or its case in
`MapScreen.Townscape.cs`, and its text in `Data/factions.json` before designing: the 3D place should keep its character.

**Match the lore, not the troop names.** Qadir was first built with onion domes, a minaret and horseshoe arches; the owner
rejected it as a mosque town. The Collegium is a science and technology people with no temples: observatories, water clocks,
glass, gears, colleges. Read the world lore (grep `docs/` for the people's name) before designing the next.

## Where it is

- Models: `tools/blender/town_models.py` (Skar parts, shared helpers, the pack writer) runs one file per further people
  (`town_azure.py`, `town_vespra.py`, `town_qadir.py`, `town_naryn.py`, `town_brinemere.py`, `town_tarn.py`, `town_orders.py`: the knight orders' chapter houses), all into `Data/meshes/town.bin`. Camp helpers and parts (barrel, sack, spear, pine, oak) come from
  `camp_models.py`.
- Scene: `MapScreen.Town3D.cs` (`Has3D`, draw, walkers, sparring, beasts, smoke) and `MapScreen.Town3D.Layout.cs`
  (`TownKit`, `KitOf`, `LayStreet`, `LayCastle`, `LayVillage`). Renderer: `CampStage.Scene.cs`.

## Adding a people

1. Write `tools/blender/town_<name>.py`: parts with a prefix (`az_` is Brevon, `vp_` Vespra, `qd_` Qadir, `nm_` Naryn, `br_` Brinemere, `tn_` Tarn), ending in `MODELS.update({...})`. Add the file
   name to the loop near the end of `town_models.py`. It runs in that namespace, so every earlier helper is there.
2. Parts needed, with these footprints (x right, y up, z toward the camera, door on +z, standing on y = 0):

   | Role (`TownKit` field) | About | Notes |
   |---|---|---|
   | House | 3.4 x 3.8 | |
   | Tavern | 9 x 4.2 | front at z = +2.1 |
   | Barracks | 5 x 4 | |
   | Keep | 8.4 x 5.2 | raised, with steps |
   | Wall | 4 long | |
   | Tower | | a man stands on a platform at y = 5 |
   | Gate | 5.6 wide | |
   | Well, Monument, Paving (4 long), Rack | | |
   | Landmark | | stands far behind the roofs; `""` for none |
   | Cottage | 4.4 x 3 | |
   | Hall (village elders) | 7.2 x 3.6 | |
   | Barn | 5 x 2.8 | no night windows |

   House, Tavern, Barracks, Keep, Cottage and Hall each need a `<name>_lit` part: the glowing quads of its windows at night.
   Register `_lit` parts with `False` (no baked shadow).
3. Add a `TownKit` in `MapScreen.Town3D.Layout.cs` (parts, troop ids for levy/foot/guard/bow/hunter, townsfolk body and boots,
   plaster, roof and leaf colours) and a case in `KitOf`. The layouts need no change unless a people lacks something they place.
4. Build, shoot, look, click through, commit.

A `TownKit` may also set `Shade` (the village trees) and `Land` (ground colours for dry country; snow still wins), `Woods` (how many background trees; Naryn puts far tents there), `Crops` (false: no
barley) and `Riders` (a mounted troop standing about the place).

## Materials

A face carries a slot, not a colour (`SlotLook` in `CampStage.Scene.cs`). Per-piece: `CANVAS` 0 (the kit's plaster), `CLOTH` 10
(faction colour), `LEAF` 11, `ROOF` 16 (the kit's roof). Fixed: wood, iron, steel, stone, leather, sack and the rest, listed at
the top of `camp_models.py`. A new slot needs: `SlotLook`, `cm.SLOT_PREVIEW`, and the clamp in `Mesh3D.cs` (it silently turned
16 into 15: red roofs). The Blender contact sheet shows slot 16 slate blue for every people. Vespra's brick is the `WOOD` slot, to
read apart from its terracotta roofs. Brinemere's brick is
`LEATHER` and `RED` mixed; its roofs and canal water are slot 16 (copper green). Tarn uses no gold (their lore).

## Commands

```bash
blender -b -P tools/blender/town_models.py                      # write Data/meshes/town.bin (--sheet out.png to look)
dotnet build -c Release -nologo -v q
# stills: town, castle, village by day, dusk, night, and the town in winter
env -u WAYLAND_DISPLAY SDL_VIDEODRIVER=x11 ALSOFT_DRIVERS=null SDL_AUDIODRIVER=dummy IRONFIELD_SAVES=/tmp/t3/saves \
  IRONFIELD_CAMPAIGN_SHOTS=/tmp/t3/shots IRONFIELD_STREET_ONLY=1 IRONFIELD_TOWN_CULTURE=azure \
  xvfb-run -a -s "-screen 0 1280x720x24" dotnet bin/Release/net10.0/Ironfield.dll
dotnet run -c Release --no-build -- --selftest CampModels
```

Motion and clicks: `--tester-saves` into a scratch `IRONFIELD_SAVES`, then run with `IRONFIELD_CLIP=x.clip
IRONFIELD_CLIP_OUT=dir SDL_VIDEODRIVER=offscreen IRONFIELD_RES=1280x720` (docs/MEDIA_HARNESS.md):

```
load test-05-sandbox
until Map
wait 1
do dress The Raven Company
do clear
do hour 11
do enter town:azure
move 0.5 0.75
wait 1
rec town
wait 6
cut
click TAVERN
wait 1
snap tavern
quit
```

Signs: town BARRACKS, MARKET, TAVERN, KEEP; castle YARD, KEEP; village GREEN, ELDERS. Make a GIF of the mp4 with ffmpeg
(palettegen/paletteuse, `flags=neighbor`).

## Gotchas

- `camp_models.py`'s `box()` winds half its faces inward. `town_models.py` overrides it (`Model`); the camp is left as it is.
- Anything placed on the knoll must be lifted by `CampStage.Height`, or it sinks inside (dark halls, missing guards).
- The renderer lights only the first 4 `Fires` and 8 `Lanterns`.
- Rolling terrain (`Roll`) left a dark blob on the left hills (cause unknown): towns use `Roll = 0` and a wider forest.
- Townsfolk need weapon `"none"` in their `Look`, or they walk with drawn swords.
- Use `ashlar` (six faces) for stonework; bevelled boxes tripled the triangles.

## Open

No river or harbour in the 3D scenes (river and port towns look inland). Bows loose no arrows. Winter village not looked at.
Frame cost not measured on real hardware.

`Data/meshes/town.bin` is gzipped (about 12 MB; 82 MB unpacked, about 757k triangles); `Mesh3D.ReadParts` tells a gzipped
pack by its first two bytes. Each commit stores it again. Load time and memory in the game are not measured. A build takes
about two minutes headless, mostly shadow baking (over the limit of a live Blender MCP call). If it grows too much: index
the vertices, or one pack a people, loaded when first seen.

## Sky

Town and camp share `MapScreen.PaintedSky` over `SkyPainter` (textures rebuilt only when the brief changes: hour, haze, size, place). The bottom row of the backdrop must stay `Sky.Horizon`, which the 3D haze fades into. The old `Clouds`/`Orb` code now serves only the painted-street fallback.
