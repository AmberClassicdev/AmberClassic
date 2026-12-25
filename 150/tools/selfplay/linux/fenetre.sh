#!/usr/bin/env bash
# Opens the window; what it says when it cannot is kept in fenetre/sortie.txt.
here=$(dirname "$(readlink -f "$0")")
export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
exec "$here/fenetre/PartiesRobots" "$here/fenetre" "$@" > "$here/fenetre/sortie.txt" 2>&1
