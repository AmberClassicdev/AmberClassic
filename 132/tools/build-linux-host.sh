#!/bin/sh
# NOT RETAIL (Amber addition): builds the Linux host package of the 1.0.0.132 line, the counterpart of the Windows release zip:
#   sh 132/tools/build-linux-host.sh <version, e.g. 0.1.18, the number the invite links name> <1.0.0.132 game folder> <AIR client folder> <new output folder>
# host/tools/build-server.ps1 builds and checks the programs (-Layout Server -Runtime linux-x64: the pins, the natives, the scan that no file of
# the game or AIR client goes in). This script lays them out as an install (app/server, app/platform, app/bootstrap), leaves out that layout's
# certificate, invite link and settings (each server makes its own), and adds linux-host/amberline.sh (install, update, rollback) with its unit.
# It writes Amberline-132-<version>-linux-x64.tar.gz and its .sha256. Needs pwsh, the .NET SDK and Zig, as build-server.ps1 does. Nothing is published.
set -eu

[ $# -eq 4 ] || { echo "Usage: sh $0 <version> <game folder> <AIR client folder> <new output folder>" >&2; exit 2; }
VERSION=$1
GAME=$2
AIR=$3
OUT=$4
printf '%s' "$VERSION" | grep -Eq '^[0-9]+\.[0-9]+\.[0-9]+$' || { echo "The version must look like 0.1.18." >&2; exit 2; }
[ ! -e "$OUT" ] || { echo "The output folder $OUT exists. Choose a new one." >&2; exit 2; }
LINE_DIR=$(cd "$(dirname "$0")/.." && pwd)
ROOT=$(cd "$LINE_DIR/.." && pwd)
[ -z "$(git -C "$ROOT" status --porcelain)" ] || { echo "The checkout has local changes: commit them first, so the package names one source commit." >&2; exit 1; }

mkdir -p "$OUT"
OUT=$(cd "$OUT" && pwd)
WORK=$(mktemp -d "$OUT/work.XXXXXX")
trap 'rm -rf "$WORK"' EXIT
# The address only fills that layout's invite link and settings, which are left out below.
pwsh -NoProfile -File "$ROOT/host/tools/build-server.ps1" -Patch 132 -Layout Server -Runtime linux-x64 -Version "$VERSION" \
  -PublicHost localhost -GameRoot "$GAME" -AirRoot "$AIR" -Output "$WORK/built"

NAME="Amberline-132-$VERSION-linux-x64"
STAGE="$WORK/$NAME"
mkdir -p "$STAGE/app/bootstrap"
mv "$WORK/built/platform/platform-data/bootstrap/companion.zip" "$STAGE/app/bootstrap/companion.zip"
rm -rf "$WORK/built/platform/platform-data"
mv "$WORK/built/server" "$WORK/built/platform" "$STAGE/app/"
chmod +x "$STAGE/app/server/Amberline.Server" "$STAGE/app/server/exehost" "$STAGE/app/platform/Amberline.Platform"
cp "$LINE_DIR/tools/linux-host/amberline.sh" "$LINE_DIR/tools/linux-host/amberline-132.service" "$LINE_DIR/tools/linux-host/README.txt" "$STAGE/"
chmod +x "$STAGE/amberline.sh"
# The app folder's own BUILD.json, as the Windows zip has it (HostVersion reads the version from it), and the list amberline.sh checks.
python3 -I - "$WORK/built/BUILD.json" "$STAGE/app" <<'PY'
import hashlib, json, os, sys
built, app = sys.argv[1:]
with open(built, encoding="utf-8-sig") as source: build = json.load(source)
files = []
for folder, _, names in os.walk(app):
    for name in names:
        path = os.path.join(folder, name)
        with open(path, "rb") as data: digest = hashlib.file_digest(data, "sha256").hexdigest()
        files.append({"path": os.path.relpath(path, app), "bytes": os.path.getsize(path), "sha256": digest.upper()})
files.sort(key=lambda file: file["path"])
build["component"], build["files"] = "amberline-host", files
with open(os.path.join(app, "BUILD.json"), "w", encoding="utf-8") as out: json.dump(build, out, indent=2)
with open(os.path.join(app, "SHA256SUMS"), "w", encoding="utf-8") as out:
    out.writelines(f"{file['sha256'].lower()}  {file['path']}\n" for file in files)
PY
if find "$STAGE" -name '*.pfx' | grep -q .; then echo "The package holds a certificate." >&2; exit 1; fi

tar -C "$WORK" --owner=0 --group=0 --numeric-owner -czf "$OUT/$NAME.tar.gz" "$NAME"
(cd "$OUT" && sha256sum "$NAME.tar.gz" > "$NAME.tar.gz.sha256")
echo "Built $OUT/$NAME.tar.gz"
