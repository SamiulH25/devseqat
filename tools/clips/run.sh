#!/bin/bash
# tools/clips/run.sh OUTDIR [name.clip...]: record trailer clips off-screen and silent, one at a time (docs/MEDIA_HARNESS.md).
# Kept off the rest of the machine: four cores at the lowest priority, the graphics card encodes. Never the player's saves.
set -e
cd "$(dirname "$0")/../.."
out=$(realpath -m "${1:?output folder}"); shift
[ $# -gt 0 ] || set -- $(cd tools/clips; ls *.clip)
home="$PWD/media/clip-home"; mkdir -p "$home/saves" "$out"
exec 9>"$home/lock"; flock 9
game() { env -u DISPLAY -u WAYLAND_DISPLAY SDL_VIDEODRIVER=offscreen ALSOFT_DRIVERS=null SDL_AUDIODRIVER=dummy IRONFIELD_SAVES="$home/saves" \
    taskset -c 0-3 nice -n 19 timeout 900 dotnet bin/Release/net10.0/Ironfield.dll "$@"; }
ls "$home"/saves/test-* >/dev/null 2>&1 || game --tester-saves
for c; do
    cp tools/clips/settings.json "$home/settings.json"
    IRONFIELD_RES=1920x1080 IRONFIELD_CLIP="$PWD/tools/clips/$c" IRONFIELD_CLIP_OUT="$out" game 2>&1 | grep -v ALSOFT || true
done
