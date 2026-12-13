#!/usr/bin/env bash
# Builds dist/Ironfield-x86_64.AppImage: a self-contained linux-x64 publish in an AppDir (needs no .NET on the target; Fedora
# supplies the GL, X11/Wayland and audio libraries). Saves and settings go to ~/.config/Ironfield as usual.
# Needs `appimagetool` (on PATH, or dist/appimagetool-x86_64.AppImage, or APPIMAGETOOL=/path). Without it, stops after the AppDir.
set -euo pipefail
cd "$(dirname "$0")/.."
OUT=dist; APPDIR=$OUT/Ironfield.AppDir
rm -rf "$APPDIR"; mkdir -p "$APPDIR/usr/bin" "$OUT"
dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=false -p:PublishReadyToRun=true -o "$APPDIR/usr/bin"
cat > "$APPDIR/AppRun" <<'R'
#!/bin/sh
HERE="$(dirname "$(readlink -f "$0")")"
cd "$HERE/usr/bin"
exec "$HERE/usr/bin/Ironfield" "$@"
R
chmod +x "$APPDIR/AppRun"
cat > "$APPDIR/Ironfield.desktop" <<'D'
[Desktop Entry]
Type=Application
Name=Ironfield
Comment=A 2.5D medieval battle and campaign game
Exec=Ironfield
Icon=ironfield
Categories=Game;StrategyGame;
Terminal=false
D
cp Icon.png "$APPDIR/ironfield.png" # painted by tools/icon.py
for n in 16 32 48 64 128 256; do
  d="$APPDIR/usr/share/icons/hicolor/${n}x${n}/apps"; mkdir -p "$d"
  python3 - "$n" "$d/ironfield.png" <<'P'
import sys
from PIL import Image
im = Image.open("Icon.ico"); im.size = (int(sys.argv[1]),) * 2; im.load(); im.save(sys.argv[2])
P
done
mkdir -p "$APPDIR/usr/share/icons/hicolor/512x512/apps"; cp Icon.png "$APPDIR/usr/share/icons/hicolor/512x512/apps/ironfield.png"
cp "$APPDIR/ironfield.png" "$APPDIR/.DirIcon"
chmod -R a+rX "$APPDIR" # every user can read it, and run what its owner can
TOOL=${APPIMAGETOOL:-$(command -v appimagetool || true)}
[ -n "$TOOL" ] || { [ -x "$OUT/appimagetool-x86_64.AppImage" ] && TOOL=$OUT/appimagetool-x86_64.AppImage; }
if [ -z "${TOOL:-}" ]; then echo "AppDir ready at $APPDIR; appimagetool not found, so no AppImage was packed."; exit 0; fi
ARCH=x86_64 "$TOOL" --no-appstream "$APPDIR" "$OUT/Ironfield-x86_64.AppImage.tmp"
mv -f "$OUT/Ironfield-x86_64.AppImage.tmp" "$OUT/Ironfield-x86_64.AppImage"
ls -lh "$OUT/Ironfield-x86_64.AppImage"
