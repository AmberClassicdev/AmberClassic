AMBERLINE 150 ON A LINUX SERVER

This package holds no game or AIR client file. Copy your own 1.0.0.150 game folder and AIR 1.70 client folder to the server first.

Needs: x86-64, glibc 2.28 or newer, libstdc++6, OpenSSL 3, ICU (libicu), python3, curl, systemd, and a kernel that runs 32-bit programs
(amberline.sh checks this). Tested on Ubuntu 24.04.

  sudo sh amberline.sh install  /opt/amberline-150 --game <game folder> --air <AIR client folder> --host play150.example.org --ip 203.0.113.5
  sudo sh amberline.sh update   /opt/amberline-150      from the new package; accounts and settings stay
  sudo sh amberline.sh rollback /opt/amberline-150      back to the version before
  sudo sh amberline.sh page     /opt/amberline-150      a new link to the host's page, good for 2 minutes

--game is the folder that holds "League of Legends.exe". In a copied Amberline game folder that is
game/projects/lol_game_client/releases/0.0.0.51; copy the whole game folder, because the server scripts (0.0.0.68) and the language files stand
beside it, with LEVELS/Map2 and LEVELS/Map6 (the autumn and winter maps) in it: the service cannot download them into a folder it may only read.
The 2011 launcher is optional: add --launcher <its folder on this server> to install or settings to share it with players. Later runs of
settings keep that folder while it is there.
The service runs as the account "amberline", which must be able to read these folders: chmod -R a+rX,go-w <folder>

Moving a Windows server here: stop it, copy its data folder to /opt/amberline-150/data, then install. The accounts, and the certificate that
the players' invite links pin (data/remote/host.pfx), come with it. To bring newer data over later: systemctl stop amberline-150, replace
/opt/amberline-150/data, run "settings" with the same --game, --air, --host, --ip and --launcher as install, then systemctl start amberline-150.
Players whose invite link names another address than --host need a new link, unless that address leads to this server too.

Open TCP 8591 and one UDP port for each game at a time from 5419 (4 games: 5419-5422; install says which), on the server and at the
hosting provider. Keep every other Amberline port closed. The host's page answers on the server itself only: open an SSH tunnel from your PC, ssh -L 8590:127.0.0.1:8590 <user>@<server>, and use the link "page" gives.

Sharing the game files with players (Settings) works when the folders hold no link. The logs are in data/logs and in: journalctl -u amberline-150
