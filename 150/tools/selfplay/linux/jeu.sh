#!/usr/bin/env bash
# Starts jeu.py with the package's own Python.
here=$(dirname "$(readlink -f "$0")")
exec env -u PYTHONHOME -u PYTHONPATH PYTHONNOUSERSITE=1 PYTHONDONTWRITEBYTECODE=1 "$here/python/bin/python3.12" "$here/jeu.py" "$@"
