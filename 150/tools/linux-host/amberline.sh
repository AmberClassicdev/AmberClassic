#!/bin/sh
# NOT RETAIL (Amber addition): installs, updates and rolls back Amberline 150 on a Linux server, as a systemd service.
#   sudo sh amberline.sh install  <install folder> --game <folder> --air <folder> --host <name or IPv4> [--ip <IPv4>] [--launcher <folder>]
#   sudo sh amberline.sh settings <install folder> --game <folder> --air <folder> --host <name or IPv4> [--ip <IPv4>] [--launcher <folder>]
#   sudo sh amberline.sh update   <install folder> [--now]
#   sudo sh amberline.sh rollback <install folder> [--now]
#   sudo sh amberline.sh page     <install folder>
# install and update run from the unpacked package. The install folder holds app (the program), app.previous (the version before the last
# update) and data (settings, accounts, the certificate of the invite links, logs). An update never touches data, the game or the AIR client.
# To move a Windows server here, copy its data folder to <install folder>/data before install: accounts, certificate and settings are kept, and
# only the folders and the address in data/platform.json are changed (the file before is kept as platform.json.before-linux).
# With the service stopped, settings does that last step again, after data was replaced by a newer copy of the Windows one.
# The 2011 launcher is optional. --launcher names its folder here; without it, the folder data/platform.json names stays when it is on this
# machine, and is taken out, with a message, when it is not (a Windows path).
# A matches check comes first: with a match running, update and rollback refuse unless --now is given, because a restart ends it.
# page prints a new link to the host's page, good for 2 minutes and one use (a second start of the program asks the running one's page to open;
# with no browser on the server, its log holds the link).
# --no-service: lays the files out and stops there (no user, no systemd).
set -eu

SERVICE=amberline-150
RUNAS=amberline
MARKER=amberline-150-install.json
fail() { echo "$*" >&2; exit 1; }
usage() { sed -n '3,7s/^#   //p' "$0" >&2; exit 2; }

[ $# -ge 2 ] || usage
ACTION=$1
INSTALL=$2
shift 2
GAME= AIR= HOST= IP= LAUNCHER= NOW= SERVICED=1
while [ $# -gt 0 ]; do
  case $1 in
    --game|--air|--host|--ip|--launcher)
      [ $# -ge 2 ] || usage
      case $1 in --game) GAME=$2 ;; --air) AIR=$2 ;; --host) HOST=$2 ;; --ip) IP=$2 ;; --launcher) LAUNCHER=$2 ;; esac
      shift 2 ;;
    --now) NOW=1; shift ;;
    --no-service) SERVICED=; shift ;;
    *) usage ;;
  esac
done
case $INSTALL in /*) ;; *) fail "Give the install folder's full path." ;; esac
INSTALL=${INSTALL%/}
# The path goes into the unit file and into sed: plain characters only.
printf '%s' "$INSTALL" | grep -Eq '^/[A-Za-z0-9._/-]+$' || fail "The install folder may only have letters, digits, dots, hyphens and underscores, and may not be /."
[ -z "$SERVICED" ] || [ "$(id -u)" = 0 ] || fail "Run this with sudo."
HERE=$(cd "$(dirname "$0")" && pwd)

check_package() {
  [ -f "$HERE/app/SHA256SUMS" ] || fail "Run amberline.sh from the unpacked Linux package."
  (cd "$HERE/app" && sha256sum --quiet -c SHA256SUMS) || fail "The package is damaged. Unpack it again. Nothing was changed."
}
# The game's own program is 32-bit, and exehost runs its movement code: a kernel without 32-bit programs cannot host a match.
check_machine() {
  code=0
  "$HERE/app/server/exehost" >/dev/null 2>&1 </dev/null || code=$?
  [ "$code" != 126 ] && [ "$code" != 127 ] || fail "This machine cannot run 32-bit programs, which the game needs. Nothing was changed."
}
# The server's own check of the game folder, with the version about to run. It starts no match.
check_game() {
  scratch=$(mktemp -d)
  GAME_DATA_ROOT=$1 AIR_CLIENT_ROOT=$2 "$3/app/server/Amberline.Server" --solo --ephemeral --validate-only --log-dir "$scratch" >"$scratch/output" 2>&1 ||
    { tail -n 20 "$scratch/output" >&2; rm -rf "$scratch"; fail "The server does not accept these folders on this machine (above). Nothing was changed."; }
  rm -rf "$scratch"
}
# The folder that holds the whole game: the server scripts and the language files stand beside the release.
game_top() { printf '%s' "${GAME%/projects/lol_game_client/releases/*}"; }
# Every file, not one: a copy can leave some files to their old owner only, and a match then fails on that champion or spell.
check_readable() {
  runuser -u $RUNAS -- test -r "$1" && runuser -u $RUNAS -- test -x "$1" ||
    fail "The account $RUNAS cannot open $1. Give it read access to that folder and to the ones above it, then try again. Amberline was not started."
  locked=$(runuser -u $RUNAS -- find -L "$1" ! -readable -print -quit 2>/dev/null || true)
  [ -z "$locked" ] || fail "The account $RUNAS cannot read $locked. This gives it read access: chmod -R a+rX '$1'. Then try again. Amberline was not started."
}
setting() { python3 -I -c 'import json, sys; print(json.load(open(sys.argv[1], encoding="utf-8-sig")).get(sys.argv[2]) or "")' "$INSTALL/data/platform.json" "$1"; }
check_idle() {
  [ -n "$NOW" ] || ! pgrep -f "^$INSTALL/app/server/Amberline.Server" >/dev/null || fail "A match is running. Wait for its end, or add --now to end it. Nothing was changed."
}
# The ports players reach: the friends' port, and one UDP port for each game at a time (Settings, Games at once).
ports() {
  python3 -I - "$INSTALL/data/platform.json" <<'PY'
import json, sys
with open(sys.argv[1], encoding="utf-8-sig") as source: settings = json.load(source)
first = settings.get("firstGamePort") or 5419
print(f"TCP {settings.get('remotePort') or 8591} and UDP {first}-{first + (settings.get('maxGames') or 4) - 1}")
PY
}
healthy() {
  port=$(setting httpPort)
  for _ in $(seq 1 60); do
    if systemctl is-active --quiet $SERVICE && curl -fsS --noproxy '*' --max-time 2 "http://127.0.0.1:${port:-8590}/health" 2>/dev/null | grep -q 'Amberline.AirPlatform'; then return 0; fi
    sleep 2
  done
  return 1
}
unit() {
  sed -e "s|@INSTALL@|$INSTALL|g" -e "s|@USER@|$RUNAS|g" "$1" > /etc/systemd/system/$SERVICE.service
  systemctl daemon-reload
}
copy_app() {
  rm -rf "$INSTALL/app.next"
  cp -R "$HERE/app" "$INSTALL/app.next"
  cp "$HERE/amberline-150.service" "$INSTALL/app.next/amberline-150.service"
  chmod -R u+rwX,go+rX,go-w "$INSTALL/app.next"
  [ -z "$SERVICED" ] || chown -R root:root "$INSTALL/app.next"
}

# The game and AIR folders, and the name and address players reach, from the command line.
read_places() {
  [ -n "$GAME" ] && [ -n "$AIR" ] && [ -n "$HOST" ] || usage
  command -v python3 >/dev/null && command -v curl >/dev/null || fail "Install python3 and curl first."
  GAME=$(cd "$GAME" && pwd -P) && AIR=$(cd "$AIR" && pwd -P) || fail "The game or AIR client folder was not found."
  [ -f "$GAME/League of Legends.exe" ] || fail "$GAME has no League of Legends.exe. In a copied Amberline game folder, that is game/projects/lol_game_client/releases/0.0.0.51."
  [ -f "$AIR/LolClient.swf" ] || fail "$AIR has no LolClient.swf."
  printf '%s' "$HOST" | grep -Eq '^[A-Za-z0-9.-]{1,253}$' || fail "--host is the bare name or IPv4 address players reach."
  ipv4() { printf '%s' "$1" | python3 -I -c 'import ipaddress, sys; ipaddress.IPv4Address(sys.stdin.read())' 2>/dev/null; }
  if [ -z "$IP" ]; then ipv4 "$HOST" && IP=$HOST || fail "--host is a name: give this server's public IPv4 address with --ip."; fi
  ipv4 "$IP" || fail "--ip is this server's public IPv4 address."
  if [ -n "$LAUNCHER" ]; then
    LAUNCHER=$(cd "$LAUNCHER" && pwd -P) && [ -f "$LAUNCHER/LoLLauncher.exe" ] || fail "The --launcher folder has no LoLLauncher.exe."
  elif [ -f "$INSTALL/data/platform.json" ]; then
    LAUNCHER=$(setting launcherRoot)
    case $LAUNCHER in /*) [ -f "$LAUNCHER/LoLLauncher.exe" ] || LAUNCHER= ;; *) LAUNCHER= ;; esac
  fi
}
write_places() {
  python3 -I - "$INSTALL/data/platform.json" "$GAME" "$AIR" "$HOST" "$IP" "$LAUNCHER" <<'PY'
import json, os, shutil, sys
path, game, air, host, ip, launcher = sys.argv[1:]
settings = {}
if os.path.exists(path):
    with open(path, encoding="utf-8-sig") as source: settings = json.load(source)
    if not os.path.exists(path + ".before-linux"): shutil.copy2(path, path + ".before-linux")
    moved = settings.get("publicHost")
    if moved and moved != host: print(f"The invite links named {moved}. They now name {host}: players with an older link need a new one unless {moved} leads here too.")
settings.update(dataRoot=game, airRoot=air, serverExecutable="", publicHost=host, gameHost=ip)
# read_places left it empty when the folder is not on this machine: a Windows path means nothing here.
before = settings.pop("launcherRoot", None)
if launcher: settings["launcherRoot"] = launcher
elif before: print(f"The 2011 launcher folder {before} is not on this machine or has no LoLLauncher.exe, so players no longer get the launcher. Copy it here and run settings with --launcher <folder> to share it again.")
with open(path + ".next", "w", encoding="utf-8") as out: json.dump(settings, out, indent=2)
os.replace(path + ".next", path)
PY
}

case $ACTION in
install)
  [ ! -e "$INSTALL/$MARKER" ] || fail "Amberline is already installed in $INSTALL. Use update."
  [ -z "$SERVICED" ] || [ ! -e /etc/systemd/system/$SERVICE.service ] || fail "The service $SERVICE already exists on this machine. Nothing was changed."
  [ ! -e "$INSTALL/app" ] || fail "$INSTALL already has an app folder. Choose another folder."
  read_places
  check_package
  check_machine
  check_game "$GAME" "$AIR" "$HERE"
  if [ -n "$SERVICED" ]; then
    id $RUNAS >/dev/null 2>&1 || useradd --system --no-create-home --home-dir "$INSTALL/data" --shell /usr/sbin/nologin $RUNAS
    check_readable "$(game_top)"
    check_readable "$AIR"
    [ -z "$LAUNCHER" ] || check_readable "$LAUNCHER"
  fi
  mkdir -p "$INSTALL/data"
  copy_app
  mv "$INSTALL/app.next" "$INSTALL/app"
  write_places
  # The Platform finds its data folder by this file.
  printf '%s\n' '{ "about": "This folder is an Amberline install; Amberline finds its data folder through this file." }' > "$INSTALL/$MARKER"
  if [ -z "$SERVICED" ]; then echo "Laid out in $INSTALL. No service was made."; exit 0; fi
  chown -R $RUNAS: "$INSTALL/data"
  chmod 700 "$INSTALL/data"
  unit "$INSTALL/app/amberline-150.service"
  systemctl enable --quiet --now $SERVICE
  healthy || fail "Amberline was installed but does not answer. See: journalctl -u $SERVICE and $INSTALL/data/logs"
  echo "Amberline runs. Open $(ports) in the firewall. The host's page answers on this machine only. For a link to it:"
  echo "  sudo sh $HERE/amberline.sh page $INSTALL" ;;
settings)
  [ -e "$INSTALL/$MARKER" ] || fail "There is no Amberline in $INSTALL."
  [ -f "$INSTALL/data/platform.json" ] || fail "$INSTALL/data has no platform.json."
  [ -z "$SERVICED" ] || ! systemctl is-active --quiet $SERVICE || fail "Stop the service first: systemctl stop $SERVICE. Nothing was changed."
  read_places
  check_game "$GAME" "$AIR" "$INSTALL"
  if [ -n "$SERVICED" ]; then
    check_readable "$(game_top)"
    check_readable "$AIR"
    [ -z "$LAUNCHER" ] || check_readable "$LAUNCHER"
  fi
  write_places
  if [ -n "$SERVICED" ]; then
    chown -R $RUNAS: "$INSTALL/data"
    chmod 700 "$INSTALL/data"
  fi
  echo "data/platform.json names the new folders and address. Start Amberline with: systemctl start $SERVICE" ;;
update)
  [ -e "$INSTALL/$MARKER" ] || fail "There is no Amberline in $INSTALL."
  check_package
  check_machine
  check_game "$(setting dataRoot)" "$(setting airRoot)" "$HERE"
  check_idle
  copy_app
  [ -z "$SERVICED" ] || systemctl stop $SERVICE
  rm -rf "$INSTALL/app.previous"
  mv "$INSTALL/app" "$INSTALL/app.previous"
  mv "$INSTALL/app.next" "$INSTALL/app"
  [ -n "$SERVICED" ] || { echo "Updated the files."; exit 0; }
  unit "$INSTALL/app/amberline-150.service"
  systemctl enable --quiet $SERVICE
  systemctl start $SERVICE || true
  if healthy; then echo "Updated. The version before is in app.previous (rollback brings it back)."; exit 0; fi
  echo "The new version does not answer. The version before comes back." >&2
  systemctl stop $SERVICE || true
  rm -rf "$INSTALL/app.failed"
  mv "$INSTALL/app" "$INSTALL/app.failed"
  mv "$INSTALL/app.previous" "$INSTALL/app"
  unit "$INSTALL/app/amberline-150.service"
  systemctl start $SERVICE
  healthy || fail "The version before does not answer either. See: journalctl -u $SERVICE and $INSTALL/data/logs"
  fail "The update was undone; the version before runs again. The refused one is in app.failed." ;;
page)
  [ -e "$INSTALL/$MARKER" ] || fail "There is no Amberline in $INSTALL."
  systemctl is-active --quiet $SERVICE || fail "Amberline does not run. Start it with: systemctl start $SERVICE"
  (cd "$INSTALL/data" && HOME="$INSTALL/data" runuser -u $RUNAS -- "$INSTALL/app/platform/Amberline.Platform" --home) >/dev/null 2>&1 || true
  link=$(cat "$INSTALL"/data/logs/*.log | grep -o 'http://127\.0\.0\.1:[0-9]*/open?c=[A-Za-z0-9._-]*' | tail -n 1)
  [ -n "$link" ] || fail "No link was found. See $INSTALL/data/logs"
  port=$(setting httpPort | grep . || echo 8590)
  echo "From your own PC: ssh -L $port:127.0.0.1:$port <user>@<server>, then open within 2 minutes:"
  echo "$link" ;;
rollback)
  [ -e "$INSTALL/$MARKER" ] && [ -d "$INSTALL/app.previous" ] || fail "There is no version before in $INSTALL/app.previous."
  check_idle
  [ -z "$SERVICED" ] || systemctl stop $SERVICE
  mv "$INSTALL/app" "$INSTALL/app.next"
  mv "$INSTALL/app.previous" "$INSTALL/app"
  mv "$INSTALL/app.next" "$INSTALL/app.previous"
  [ -n "$SERVICED" ] || { echo "Swapped the files."; exit 0; }
  unit "$INSTALL/app/amberline-150.service"
  systemctl start $SERVICE
  healthy || fail "Amberline does not answer. See: journalctl -u $SERVICE and $INSTALL/data/logs"
  echo "The version before runs again." ;;
*) usage ;;
esac
