#!/usr/bin/env bash
# Head of parties-robots-bazzite.run: unpacks what follows the last line into ~/parties-robots (or the folder given), adds a menu entry and opens the program.
# Run again over an older one, it keeps the results, the kept games, what was learned and the settings.
set -euo pipefail
dossier=${1:-$HOME/parties-robots}
echo "Parties de robots, version __VERSION__"
fail() { echo; echo "Installation arrêtée : $1"; echo "Rien n'a été changé."; exit 1; }
[ "$(uname -m)" = x86_64 ] || fail "ce programme demande un processeur x86-64."
[ "$(id -u)" != 0 ] || [ "${PARTIES_ROBOTS_ROOT:-}" = 1 ] || fail "lance-le sans sudo, avec ton compte normal."
if [ -e "$dossier" ] && [ ! -f "$dossier/robots.py" ]; then fail "le dossier $dossier existe déjà et contient autre chose. Renomme-le puis recommence."; fi
mkdir -p "$(dirname "$dossier")"
libre=$(df -Pk "$(dirname "$dossier")" | awk 'NR==2 {print int($4/1048576)}')
[ "$libre" -ge 13 ] || fail "il reste $libre Go sur le disque, il en faut 13."
echo "Contrôle du fichier..."
[ "$(tail -n +__LINE__ "$0" | sha256sum | cut -d' ' -f1)" = __SHA__ ] || fail "le fichier est incomplet. Télécharge-le de nouveau."
if [ -f "$dossier/fenetre/programme.lock" ] && ! flock -n "$dossier/fenetre/programme.lock" true; then fail "« Parties de robots » est ouvert. Ferme sa fenêtre, puis recommence."; fi
# The tool names a game after its own build: a series begun with another one would be played again and counted twice.
for journal in "$dossier"/resultats/*.jsonl; do
    if [ -s "$journal" ] && [ ! -f "${journal%.jsonl}.fini" ]; then fail "la série $(basename "$journal" .jsonl) est en cours. Laisse-la finir, puis recommence : le nouveau jeu fausserait son score."; fi
done
tournait=non
if [ -f "$dossier/verrou" ] && ! flock -n "$dossier/verrou" true; then tournait=oui; echo "Arrêt des parties en cours, une minute au plus..."; bash "$dossier/robots.sh" stop; fi
neuf="$dossier.nouveau"
rm -rf "$neuf"; mkdir -p "$neuf"
trap 'rm -rf "$neuf"' EXIT
echo "Décompression dans $dossier..."
tail -n +__LINE__ "$0" | tar -xJf - -C "$neuf"
bash "$neuf/robots.sh" check || fail "un élément ne marche pas sur ce PC. Copie le texte ci-dessus dans la discussion du projet."
if [ -d "$dossier" ]; then
    for garde in resultats parties boucle boucle-tt boucle-aram boucle-dominion envois reglages.json fenetre/parties fenetre/matchs-regardes fenetre/series-de-la-file.txt; do
        if [ -e "$dossier/$garde" ]; then rm -rf "${neuf:?}/$garde"; mv "$dossier/$garde" "$neuf/$garde"; fi
    done
    rm -rf "$dossier"
fi
mv "$neuf" "$dossier"
menu="$HOME/.local/share/applications"
mkdir -p "$menu"
printf '[Desktop Entry]\nType=Application\nName=Parties de robots\nComment=Robots contre robots et apprentissage\nExec=bash "%s/fenetre.sh"\nIcon=applications-games\nTerminal=false\nCategories=Game;\n' "$dossier" > "$menu/parties-robots.desktop"
update-desktop-database "$menu" 2>/dev/null || true
echo; echo "Installé. « Parties de robots » est maintenant dans le menu des applications."
if [ $tournait = oui ]; then echo "Reprise des parties..."; bash "$dossier/robots.sh" start; fi
if [ -t 0 ] && [ -n "${DISPLAY:-}" ]; then
    read -r -p "Entrée pour ouvrir le logiciel. Tu pourras fermer ce terminal."
    setsid bash "$dossier/fenetre.sh" < /dev/null > /dev/null 2>&1 &
    sleep 4
    if ! kill -0 $! 2>/dev/null; then echo "Le logiciel ne s'est pas ouvert :"; tail -n 5 "$dossier/fenetre/sortie.txt"; echo "En attendant, le même programme marche dans ce terminal : bash \"$dossier/robots.sh\""; fi
elif [ -t 0 ]; then echo "Sans écran : bash \"$dossier/robots.sh\""; fi
exit 0
