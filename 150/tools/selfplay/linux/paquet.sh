#!/usr/bin/env bash
# Builds parties-robots-bazzite.run. The game's data and what was learned come from the owner's own files, never from the repository.
#   paquet.sh <tool: self-contained linux-x64 publish> <exehost> <game: the folder that holds projects/> <python: bin/, lib/ with numpy> <saved: juge/ and refonte/> <version> <out.run>
set -euo pipefail
tool=$1; exehost=$2; game=$3; python=$4; saved=$5; version=$6; out=$7
here=$(cd "$(dirname "$0")" && pwd)
p=$(mktemp -d); trap 'rm -rf "$p"' EXIT
mkdir -p "$p"/{exehost,judge,reglages,modeles,boucle,resultats,parties}
cp -r "$tool" "$p/outil"; cp "$exehost" "$p/exehost/exehost"; cp -r "$game" "$p/jeu"; cp -a "$python" "$p/python"
cp -r "$here/../../../scripts" "$p/scripts"
cp "$here"/../judge/{judge,advise,limits,cycle}.py "$p/judge/"
cp "$here"/{robots.py,robots.sh,file.txt,MODE-EMPLOI.txt} "$p/"
cp "$saved"/refonte/profils/boss.json "$saved"/juge/reglages/{prudent,bots,bots-sans-reglages-boss}.json "$p/reglages/"
cp "$saved"/juge/boucle/{gen-5,state}.json "$p/boucle/"
sed 's#/CHEMIN/juge/prudent.json#/CHEMIN/reglages/prudent.json#; s#/CHEMIN/juge/boucle/#/CHEMIN/boucle/#' "$saved/juge/reglages/duels2.json" > "$p/modeles/duels2.json"
echo "$version" > "$p/VERSION"
find "$p" -name __pycache__ -prune -exec rm -rf {} +
chmod -R u+rwX,go+rX,go-w "$p"; chmod +x "$p"/{robots.sh,exehost/exehost,outil/Amberline.Tools,python/bin/python3.12}
tar -C "$p" --owner=0 --group=0 --sort=name -cf - . | xz -T0 -6 > "$out.tar.xz"
lines=$(($(wc -l < "$here/installer.sh") + 1))
sed "s/__VERSION__/$version/; s/__LINE__/$lines/g; s/__SHA__/$(sha256sum "$out.tar.xz" | cut -d' ' -f1)/" "$here/installer.sh" > "$out"
cat "$out.tar.xz" >> "$out"; rm "$out.tar.xz"
ls -la "$out"
