#!/usr/bin/env bash
# Starts robots.py with the package's own Python; on an error the window stays open.
here=$(dirname "$(readlink -f "$0")")
env -u PYTHONHOME -u PYTHONPATH PYTHONNOUSERSITE=1 PYTHONDONTWRITEBYTECODE=1 "$here/python/bin/python3.12" "$here/robots.py" "$@"
status=$?
if [ $status -ne 0 ] && [ $# -eq 0 ]; then read -r -p "Le programme s'est arrêté sur une erreur ($status). Entrée pour fermer."; fi
exit $status
