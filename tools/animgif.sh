#!/bin/sh
# animgif.sh out.gif "clip,clip" [seconds] [front|side]: the named IRONFIELD_ANIM clips together as a looping GIF, three a row.
set -e
out=$(realpath -m "$1"); clips=$2; secs=${3:-4}; view=${4:-front}
frames=$((secs*15)); [ $frames -gt 90 ] && frames=90
dir=$(mktemp -d); trap 'rm -rf "$dir"' EXIT
cd "$(dirname "$0")/.."
env -u DISPLAY -u WAYLAND_DISPLAY ALSOFT_DRIVERS=null SDL_AUDIODRIVER=dummy IRONFIELD_SAVES="$dir/saves" \
    IRONFIELD_ANIM="$dir" IRONFIELD_ANIM_ONLY="$clips" IRONFIELD_ANIM_COLS=$frames \
    xvfb-run -a -s "-screen 0 1280x720x24" dotnet run -c Release --no-build >/dev/null
sheet=$dir/anim-$view.png
i=0
while [ $i -lt $frames ]; do
    magick "$sheet" -crop 460x+$((i*460))+0 +repage -crop 460x240 +repage miff:- |
        magick montage - -tile 3x -geometry +2+2 -background '#404638' "$dir/f$(printf %03d $i).png"
    i=$((i+1))
done
magick -delay $((100*secs/frames)) -loop 0 "$dir"/f*.png +dither -filter point -resize 100% -layers Optimize "$out"
