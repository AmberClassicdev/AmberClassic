#!/usr/bin/env bash
# SteamOS / Linux: starts the program from its own folder, and keeps the machine awake while it is open.
cd "$(dirname "$(readlink -f "$0")")" || exit 1
chmod +x pwsh/pwsh outil/Amberline.Tools exehost/exehost 2>/dev/null
# .NET needs ICU for languages; without it, it runs with none.
if ! (ldconfig -p 2>/dev/null || /sbin/ldconfig -p 2>/dev/null) | grep -q libicuuc; then export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1; fi
export DOTNET_CLI_TELEMETRY_OPTOUT=1 POWERSHELL_TELEMETRY_OPTOUT=1 POWERSHELL_UPDATECHECK=Off
run=(./pwsh/pwsh -NoProfile -File programme/console.ps1)
if command -v systemd-inhibit >/dev/null 2>&1 && systemd-inhibit --what=idle:sleep true >/dev/null 2>&1; then
    run=(systemd-inhibit --what=idle:sleep "--who=Parties de robots" "--why=Parties en cours" "${run[@]}")
else
    echo "Attention : la mise en veille n'est pas bloquée. Règle-la sur « jamais » dans les réglages d'énergie."
fi
# KDE's own power settings also have to be told.
command -v kde-inhibit >/dev/null 2>&1 && run=(kde-inhibit --power --screenSaver "${run[@]}")
"${run[@]}"
status=$?
if [ $status -ne 0 ]; then read -r -p "Le programme s'est arrêté sur une erreur ($status). Entrée pour fermer."; fi
