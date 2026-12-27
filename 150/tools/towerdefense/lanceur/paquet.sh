#!/bin/bash
# paquet.sh <dossier des cartes fabriquées> <HudChat.gfx modifié> <zip Amberline 150 pour Windows (exehost.exe, amberline_enet.dll)> <copie du client déjà préparée> <sortie.zip>
# Assemble le mode pour un PC Windows. La sortie contient des fichiers dérivés du client : jamais dans le dépôt.
set -e; H=$(cd "$(dirname "$0")" && pwd); T=$(mktemp -d); D="$T/Tower Defense"; mkdir -p "$D/serveur"
(cd "$H/../../.."; dotnet publish src/Amberline.Server -c Release -r win-x64 --self-contained true -p:UseArtifactsOutput=true -p:ArtifactsPath="${PUB:-$T/pub}" -o "$D/serveur" -v q -nologo)
unzip -o -j -q "$3" 'app/server/exehost.exe' 'app/server/amberline_enet.dll' -d "$D/serveur"
for c in cercles:spirales vallees:vallees carrefour:carrefours; do mkdir -p "$D/cartes/${c#*:}"; cp -r "$1/${c%:*}/Map3" "$D/cartes/${c#*:}/"; done
cp "$2" "$D/HudChat.gfx"; cp "$H/jouer.ps1" "$H/Jouer.cmd" "$D/"
sed -i "s/\r*$/\r/" "$D/jouer.ps1" "$D/Jouer.cmd"
# Le menu des tours, les cibles, les icônes et l'unité des joueurs : ces outils s'appliquent ici à une copie en liens durs, et le paquet n'emporte que ce qu'ils ont écrit.
C="$(dirname "$4")/.paquet.$$"; cp -al "$4" "$C"; rm -rf "$C/LEVELS/Map3"; cp -r "$1/cercles/Map3" "$C/LEVELS/Map3"; touch "$T/avant"; sleep 1
python3 "$H/../pack.py" "$C"
python3 "$H/../champions/targets.py" "$C" >/dev/null; python3 "$H/../champions/icons.py" "$C"; python3 "$H/../unite.py" "$C"
mkdir "$D/ajouts"; (cd "$C"; find DATA -type f -newer "$T/avant" -print0 | xargs -0 cp --parents -t "$D/ajouts")
rm -rf "$C"
rm -f "$5"; (cd "$T"; zip -q -r -6 sortie.zip "Tower Defense"); mv "$T/sortie.zip" "$5"; rm -rf "$T"
