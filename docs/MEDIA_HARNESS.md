# Ironfield Media Harness (Press Shots, B-Roll & Website Kit)

Headless pipeline for capturing high-res press stills, frame-locked 30/60fps trailer B-roll videos, and web-ready asset bundles (with `manifest.json`) to sync into an external website repo.

## Quick Start

```bash
# List all configured press scenes and B-roll clips
python3 tools/media_harness.py presets

# Capture press stills (1080p PNG + WebP + 640px thumbnails)
python3 tools/media_harness.py press --scene golden-hills --res 1920x1080
python3 tools/media_harness.py press --scene all --res 1920x1080

# Record frame-locked B-roll footage (H.264 MP4 master + VP9 WebM + poster)
python3 tools/media_harness.py broll --clip clash-orbit --res 1920x1080 --fps 30 --seconds 6
python3 tools/media_harness.py broll --clip all --res 1920x1080

# Build the complete website asset kit & sync directly into your website folder
python3 tools/media_harness.py web-kit --res 1920x1080 --sync-to /path/to/website/public/media

# Sync an already-built kit later
python3 tools/media_harness.py sync --from media/web-kit --to /path/to/website/public/media
```

## How Frame-Locked B-Roll Works

Under headless software GL (`xvfb-run`), real-time recording drops frames. Instead, [`BattleScreen.Broll.cs`](../BattleScreen.Broll.cs) steps the battle at an exact `1 / fps` per rendered frame and streams raw RGBA frames to `frames.rgba`, which `tools/media_harness.py` encodes via `ffmpeg` into:
- **`.mp4`** (H.264 CRF 17, `yuv420p`, `+faststart` — ready for Premiere/DaVinci/YouTube and Safari)
- **`.webm`** (VP9 CRF 31 — compact muted autoplay loop for website hero banners)
- **`-poster.webp` / `-poster.jpg`** (frame captured mid-clip for `<video poster="...">`)

## Camera Presets (`--preset`)

| Preset | Motion | Best For |
| :--- | :--- | :--- |
| `hero-loop` | Gentle pendulum orbit across armies & banners | Muted website hero background video |
| `clash-orbit` | Slow orbital crane around the hottest melee clash | Trailer centerpiece B-roll |
| `march-dolly` | Low lateral dolly across the advancing front line | Trailer opener / atmosphere |
| `charge-pan` | Low tracking pan alongside heavy cavalry charge | High-energy trailer cut |
| `captain-follow` | Over-the-shoulder action behind the captain | Gameplay feel B-roll |
| `overlook-crane` | High-to-low crane descending over the field | Scale / establishing shot |

## Customizing Scenes & Engine Env Vars

Edit [`tools/media_presets.json`](../tools/media_presets.json) to add or tweak scenes (biome, weather, hour, army size, mage companies, seeds) without touching code.

Engine environment variables added for the harness:
- `IRONFIELD_RES=1920x1080` — Overrides backbuffer resolution without modifying `settings.json`.
- `IRONFIELD_BROLL=<preset>:<seconds>:<fps>:<seed>` + `IRONFIELD_BROLL_DIR=/dir` — Enables frame-locked B-roll capture.
- `IRONFIELD_PRESS_FILTER=01-array-low,11-melee-close` — Captures only matching shots from `BattleScreen.Press.cs`.

## Gameplay clips (trailer footage)

B-roll is the battle only, HUD off, silent. A clip plays the game: `IRONFIELD_CLIP=script` drives the real screens (title, creator, map,
towns, panels, battle) by scripted mouse and keys at a fixed 60 fps, and records the picture with the game's own sounds and beds.
There is no music in a clip: lay it in the edit from `Data/audio/music/`.

```bash
dotnet build -c Release
tools/clips/run.sh media/trailer-v2/raw                 # every script, one after another (~10 min)
tools/clips/run.sh /tmp/out melee.clip town.clip        # some of them
```

- Run clips one at a time, through `run.sh`. It caps the game and ffmpeg at four cores, lowest priority. Four at once with software
  x264 took every thread of a 16-thread machine, and was slower than one at a time.
- The graphics card encodes (`h264_vulkan -qp 22`); `IRONFIELD_CLIP_CODEC="-c:v libx264 -threads 2 -crf 14"` encodes on the processor. NVENC in
  ffmpeg 9 needs NVIDIA driver 610. Write to disk, not to a `/tmp` held in memory: a second is about 5 MB.
- It draws off-screen (SDL `offscreen`, EGL); `Clip.SizeWindow` sets the surface before the game is made, which MonoGame births at 800x480.
- Saves are tester saves in `media/clip-home` (made on first run); settings are `tools/clips/settings.json`.
- Commands: the summary on `Clip` and the cases in `Clip.cs`; `do <staging>` in `ScreenHost.Clip.cs`; `bot <words>` (who plays the captain) and `view` in
  `BattleScreen.Bot.cs`. `click LABEL` finds a button by its drawn text; `seen` prints every label with its place; `snap` saves a PNG.
- Staged, so say so if asked: `bot hardy` keeps the captain alive, `do champion` gives him late-game arms, `do close` sets him by the fight.
- Hours after about 18 film too dark; fights look best along the seam, pitch 0.24, zoom 12.

## Cutting the trailer

`tools/trailer/cut.py out.mp4` cuts the trailer from `media/trailer-v2`: the shot list on the beat of `battle_crimson` (122 bpm, its four stems
brought in, pulled out for the beasts and given back), captions in the game's own letters, effects and the whole mix: layered from `Data/audio/sfx`
with a hall, each sound's loudest moment laid on its cut (a shot's `sfx` and `bed`); `--stems` with `--sound` prints each bus's level by the second. `--stills` draws a frame a shot on one sheet, `--at SECONDS` one frame,
`--sound` only the mix (`out.f32`). Python with numpy, scipy, opencv-python-headless and pillow; run it under `taskset -c 0-3 nice` (~6 min:
edit and `libx264` encoding both on the processor). The hero shots are `tools/clips/trailer.clip`, `opening.clip` (the charge and the warband) and `endcard.clip`, recorded into
`media/trailer-v2/hero`. `slow 0.25` in a clip is true slow motion: the battle steps finer, so no frame is made up.
The other clips must stand in their folders (`SHOTS.md`), not in `raw`.
For shots of the foot going in: `view front ...` keeps to the front company's leading men, `view meet ...` to the ground between them and the
men they run at, `until gap 6` waits until they are that near, and `do join` puts the captain at their head.

The share copy is made with `libx264` on four cores (~1.5 min): a long `h264_vulkan` encode has hung once on this machine.

The trailer cut on 2026-12-01 or before tells the opening film's old story (Orrin's fall); the film was remade that day (docs/pre-demo/FIRST_HOUR.md), so recording the
teaser again gives other pictures. `tools/clips/teaser.clip` records the film with `captions off` (no words, bars or dips to black; the
voice off) and the captain among his charging men (`do join -8`: behind the front company's leading men). `dy` moves a shot down from under the bars.
