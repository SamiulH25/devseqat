#!/bin/sh
# animgif.sh out.gif "clip,clip" [seconds] [front|side], or --all directory [front|side].
set -eu
if [ "$1" = --all ]; then
    out=$(realpath -m "$2"); clips=""; secs=0; view=${3:-front}
else
    out=$(realpath -m "$1"); clips=$2; secs=${3:-4}; view=${4:-front}
    case "$secs" in ''|*[!0-9]*|0) echo "Expected positive whole seconds" >&2; exit 2;; esac
fi
case "$view" in front|side) ;; *) echo "Expected front or side" >&2; exit 2;; esac
dir=$(mktemp -d); trap 'rm -rf "$dir"' EXIT
cd "$(dirname "$0")/.."
env -u DISPLAY -u WAYLAND_DISPLAY ALSOFT_DRIVERS=null SDL_AUDIODRIVER=dummy IRONFIELD_SAVES="$dir/saves" \
    IRONFIELD_ANIM="$dir" IRONFIELD_ANIM_ONLY="$clips" IRONFIELD_ANIM_VIEW="$view" \
    xvfb-run -a -s "-screen 0 1280x720x24" dotnet run -c Release --no-build >/dev/null
python3 - "$dir" "$out" "$secs" <<'PY'
from pathlib import Path
import sys
from PIL import Image

folder, out, seconds = Path(sys.argv[1]), Path(sys.argv[2]), int(sys.argv[3])
clips = [line.split('\t') for line in (folder / 'clips.tsv').read_text().splitlines()]

def frames(name, count, duration):
    with Image.open(folder / (name + '.png')) as sheet:
        sheet = sheet.convert('RGB').quantize(colors=256)  # one palette across the loop
        cols = sheet.width // 460
        assert cols and sheet.height // 240 * cols >= int(count), name
        for i in range(int(count)):
            x, y = i % cols * 460, i // cols * 240
            yield sheet.crop((x, y, x + 460, y + 240))

def save(path, images, ticks):
    n = len(images)
    edges = [round(i * ticks / n) for i in range(n + 1)]
    delays = [10 * (b - a) for a, b in zip(edges, edges[1:])]
    assert min(delays) >= 20 and sum(delays) == ticks * 10
    images[0].save(path, save_all=True, append_images=images[1:], duration=delays, loop=0, optimize=False)

if not seconds:
    out.mkdir(parents=True, exist_ok=True)
    for clip in clips:
        save(out / (clip[0] + '.gif'), list(frames(*clip)), int(clip[2]))
else:
    count = min(90, seconds * 15)
    size = (464 * min(3, len(clips)), 244 * ((len(clips) + 2) // 3))
    images = [Image.new('RGB', size, '#404638') for _ in range(count)]
    for i, clip in enumerate(clips):
        source = list(frames(*clip))
        for j, image in enumerate(images):
            image.paste(source[j * len(source) // count], (2 + i % 3 * 464, 2 + i // 3 * 244))
    save(out, images, seconds * 100)
PY
