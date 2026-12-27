#!/usr/bin/env bash
# Builds parties-robots-bazzite.run. The game's data and what was learned come from the owner's own files, never from the repository.
#   paquet.sh <tool: self-contained linux-x64 publish> <the tool that has 'match watch'> <window: app/ published as one file> <exehost> <game: the folder that holds projects/> <python: bin/, lib/ with numpy> <saved: juge/ and refonte/> <version> <out.run>
set -euo pipefail
# The two tools may be one build. They are kept apart so that a new one to watch with does not have the games of a running series played again.
tool=$1; watch=$2; window=$3; exehost=$4; game=$5; python=$6; saved=$7; version=$8; out=$9
here=$(cd "$(dirname "$0")" && pwd)
p=$(mktemp -d); trap 'rm -rf "$p"' EXIT
mkdir -p "$p"/{exehost,judge,reglages,modeles,boucle,resultats,parties,fenetre}
cp -r "$tool" "$p/outil"; cp "$exehost" "$p/exehost/exehost"; cp -r "$game" "$p/jeu"; cp -a "$python" "$p/python"
cp -r "$here/../../../scripts" "$p/scripts"
cp "$here"/../judge/{judge,advise,limits,evolve,cycle}.py "$p/judge/"
cp "$here"/{robots.py,robots.sh,jeu.py,jeu.sh,fenetre.sh,file.txt,MODE-EMPLOI.txt} "$p/"
cp "$window"/PartiesRobots "$here/../generations.json" "$p/fenetre/"; cp "$here/fenetre.json" "$p/fenetre/reglages.json"
cp -r "$watch" "$p/regarder"
# What both tools have in common is packed, and unpacked, once.
(cd "$p/outil"; find . -type f) | while read -r f; do if cmp -s "$p/outil/$f" "$p/regarder/$f"; then ln -f "$p/outil/$f" "$p/regarder/$f"; fi; done
cp "$saved"/refonte/profils/boss.json "$saved"/juge/reglages/{prudent,bots,bots-sans-reglages-boss}.json "$p/reglages/"
cp "$saved"/juge/boucle/{gen-5,state}.json "$p/boucle/"
sed 's#/CHEMIN/juge/prudent.json#/CHEMIN/reglages/prudent.json#; s#/CHEMIN/juge/boucle/#/CHEMIN/boucle/#' "$saved/juge/reglages/duels2.json" > "$p/modeles/duels2.json"
cp "$here/../maps.json" "$p/reglages/cartes.json"
# What each map's learning begins with: the new bots of that map.
for carte in tt:treeline aram:aram dominion:dominion; do
    "$python/bin/python3.12" -c 'import json, sys; json.dump(json.load(open(sys.argv[1]))["profiles"][sys.argv[2]], open(sys.argv[3], "w"), indent=1)' "$here/../maps.json" "new-${carte#*:}" "$p/reglages/depart-${carte%:*}.json"
done
echo "$version" > "$p/VERSION"
find "$p" -name __pycache__ -prune -exec rm -rf {} +
chmod -R u+rwX,go+rX,go-w "$p"; chmod +x "$p"/{robots.sh,jeu.sh,fenetre.sh,exehost/exehost,outil/Amberline.Tools,regarder/Amberline.Tools,fenetre/PartiesRobots,python/bin/python3.12}
tar -C "$p" --owner=0 --group=0 --sort=name -cf - . | xz -T0 -6 > "$out.tar.xz"
lines=$(($(wc -l < "$here/installer.sh") + 1))
sed "s/__VERSION__/$version/; s/__LINE__/$lines/g; s/__SHA__/$(sha256sum "$out.tar.xz" | cut -d' ' -f1)/" "$here/installer.sh" > "$out"
cat "$out.tar.xz" >> "$out"; rm "$out.tar.xz"
ls -la "$out"
