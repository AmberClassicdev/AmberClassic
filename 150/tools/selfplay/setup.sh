#!/bin/sh
# Sets up what a headless match needs to move its units as the live server does: the client's own movement code run by exehost.
# setup.sh <game data folder> <League of Legends 1.0.0.150.exe> <folder for exehost>
# Without it a match falls back to the server's plain mover, plays out otherwise, and `match duel` and `match tune` refuse it.
set -e
data=$1; exe=$2; out=$3
here=$(cd "$(dirname "$0")" && pwd)
python3 -c 'import ziglang' 2>/dev/null || pip install -q ziglang==0.13.0
mkdir -p "$out"
printf '#!/bin/sh\nexec python3 -m ziglang "$@"\n' > "$out/zig"
chmod +x "$out/zig"
ZIG="$out/zig" sh "$here/../../native/exehost/build.sh" "$out"
[ -f "$data/League of Legends.exe" ] || cp "$exe" "$data/League of Legends.exe"
echo "export AMBERLINE_EXEHOST=$out/exehost"
