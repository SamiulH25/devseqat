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
