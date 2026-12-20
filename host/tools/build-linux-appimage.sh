#!/bin/sh
# Builds the Linux player AppImage of a published release, on Linux (appimagetool is a Linux program; build-server.ps1 runs on Windows):
#   sh host/tools/build-linux-appimage.sh <patch: 132 or 126> <version, e.g. 0.1.18> <players' app .exe of that release> <output folder>
# It renders host/src/Amberline.AirCompanion/player/linux.sh with the tokens build-server.ps1 uses, puts the players' app and
# umu-launcher inside (both checked by SHA-256) and writes <release>-Player-<version>-x86_64.AppImage with its .sha256.
# APPIMAGETOOL=<path> uses that appimagetool; otherwise the pinned one is downloaded. Nothing is published.
set -eu

[ $# -eq 4 ] || { echo "Usage: sh $0 <patch> <version> <player .exe> <output folder>" >&2; exit 2; }
PATCH=$1
VERSION=$2
EXE=$3
OUT=$4
ROOT=$(cd "$(dirname "$0")/../.." && pwd)
LINE_DIR="$ROOT/$PATCH"
[ -f "$LINE_DIR/patch.json" ] || { echo "No line $PATCH in this repository." >&2; exit 2; }
printf '%s' "$VERSION" | grep -Eq '^[0-9]+\.[0-9]+\.[0-9]+$' || { echo "The version must look like 0.1.18." >&2; exit 2; }

json() { python3 -I -c 'import json, sys; d = json.load(open(sys.argv[1], encoding="utf-8-sig")); print(eval(sys.argv[2], {}, {"d": d}))' "$LINE_DIR/patch.json" "$1"; }
RELEASE_NAME=$(json 'd["home"]["name"]')
TAG_PREFIX=$(json 'd["releaseTagPrefix"]')
RELEASE_FILE=$(printf '%s' "$RELEASE_NAME" | tr ' ' '-')
SCHEME=$(sed -n 's/.*Scheme[[:space:]]*=[[:space:]]*"\([^"]*\)".*/\1/p' "$LINE_DIR/src/Amberline.AirCompanion/InviteLink.Line.cs" | head -n 1)
[ -n "$SCHEME" ] || { echo "The line's invite scheme (InviteLink.Line.cs) was not found." >&2; exit 1; }
TAG="$TAG_PREFIX$VERSION"
APP_FILE="$RELEASE_FILE-Player-$VERSION.exe"
APP_URL="https://github.com/Amberline-Dev/Project-Amberline/releases/download/$TAG/$APP_FILE"
APP_SHA=$(sha256sum "$EXE" | cut -d' ' -f1)
NAME="$RELEASE_NAME Player"

WORK=$(mktemp -d)
trap 'rm -rf "$WORK"' EXIT
APPDIR="$WORK/AppDir"
mkdir -p "$APPDIR/cache" "$OUT"

# The player script, rendered as build-server.ps1 renders it.
sed -e "s|@LINE@|$PATCH|g" -e "s|@NAME@|$NAME|g" -e "s|@SCHEME@|$SCHEME|g" -e "s|@INSTALL@|$RELEASE_NAME|g" \
  -e "s|@PLAYERDIR@|$RELEASE_NAME Player|g" -e "s|@VERSION@|$VERSION|g" -e "s|@TAG@|$TAG|g" -e "s|@APPFILE@|$APP_FILE|g" \
  -e "s|@APPURL@|$APP_URL|g" -e "s|@APPSHA256@|$APP_SHA|g" "$ROOT/host/src/Amberline.AirCompanion/player/linux.sh" > "$APPDIR/kit.sh"
if grep -q '@[A-Z0-9]*@' "$APPDIR/kit.sh"; then echo "The player script has an unrendered token." >&2; exit 1; fi
sh -n "$APPDIR/kit.sh"

# What is inside: the players' app (the release's own file) and umu-launcher (the script's pinned file and hash).
cp "$EXE" "$APPDIR/cache/$APP_FILE"
UMU_URL=$(sed -n 's/^UMU_URL="\(.*\)"$/\1/p' "$APPDIR/kit.sh" | sed "s|\$UMU_VERSION|$(sed -n 's/^UMU_VERSION=//p' "$APPDIR/kit.sh")|g")
UMU_SHA=$(sed -n 's/^UMU_SHA256=//p' "$APPDIR/kit.sh")
curl -fsSL -o "$APPDIR/cache/umu.tar" "$UMU_URL"
printf '%s  %s\n' "$UMU_SHA" "$APPDIR/cache/umu.tar" | sha256sum -c --status - || { echo "umu-launcher did not pass its check." >&2; exit 1; }

SRC="$ROOT/host/src/Amberline.AirCompanion/player/appimage"
cp "$SRC/AppRun" "$APPDIR/AppRun"
chmod +x "$APPDIR/AppRun"
sed "s|@NAME@|$NAME|g" "$SRC/amberline-player.desktop" > "$APPDIR/amberline-player.desktop"
cp "$SRC/icon.png" "$APPDIR/amberline-player.png"
ln -s amberline-player.png "$APPDIR/.DirIcon"

# appimagetool (the continuous build; it carries the static type2 runtime, so players need no libfuse2).
TOOL=${APPIMAGETOOL:-}
if [ -z "$TOOL" ]; then
  TOOL="$WORK/appimagetool"
  curl -fsSL -o "$TOOL" https://github.com/AppImage/appimagetool/releases/download/continuous/appimagetool-x86_64.AppImage
  chmod +x "$TOOL"
fi
NAME_OUT="$RELEASE_FILE-Player-$VERSION-x86_64.AppImage"
ARCH=x86_64 APPIMAGE_EXTRACT_AND_RUN=1 "$TOOL" --no-appstream "$APPDIR" "$OUT/$NAME_OUT" > "$WORK/tool.log" 2>&1 || { cat "$WORK/tool.log" >&2; exit 1; }
chmod +x "$OUT/$NAME_OUT"
(cd "$OUT" && sha256sum "$NAME_OUT" > "$NAME_OUT.sha256")
echo "Built $OUT/$NAME_OUT ($(du -h "$OUT/$NAME_OUT" | cut -f1)), player app SHA-256 $APP_SHA."
