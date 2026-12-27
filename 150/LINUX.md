# Amberline 150 on Linux (test)

Linux support is a test. It is new, and it has been tried on only a few setups. If something goes wrong, tell the person who
invited you. Include the log file from [Sending logs](#sending-logs).

This page is for the 1.0.0.150 server (Amberline 150 Player). The 1.0.0.132 server has its own guide.

The player runs Windows programs with Wine. The game and its AIR client are the same files as on Windows: the player downloads
them from the host, as on Windows.

## What you need

- An x86-64 Linux desktop, or a Steam Deck in Desktop Mode.
- Python 3.
- About 18 GB of free disk space.
- An internet connection.

Do not run the setup as root. It installs for your user only and asks for no administrator password.

## Steps

### With the AppImage (recommended)

1. Download `Amberline-150-Player-<version>-x86_64.AppImage` from the invite page: open the invite link in your browser on the Linux PC and choose the Linux download.
2. Allow it to run. Linux asks this for every downloaded program:
   - Steam Deck and KDE: right-click the file, then **Properties**, **Permissions**, and tick **Is executable** (Plasma 6: **Allow executing file as program**).
   - GNOME (Ubuntu, Fedora): right-click the file, then **Properties**, and turn on **Executable as Program**.
3. Double-click the file. A window shows a progress bar and the time left. The first run downloads about 540 MB, then
   prepares Windows compatibility (a few minutes the first time).
4. The player's window opens. Go back to the invite page and choose **Join**, or paste the invite link in the player's window.
   The player then downloads the game (about 2.6 GB), as on Windows.

Open the AppImage again at any time to repair the install or to open the player. If a double-click does nothing, your
system may lack FUSE: run `./Amberline-150-Player-<version>-x86_64.AppImage --appimage-extract-and-run` in a terminal in
the folder of the file.

### With the script

The invite page offers the AppImage. The script is the same setup in a terminal, without the window.

1. Download `Amberline-150-Player-<version>-linux.sh` from the [releases page](https://github.com/AmberClassicdev/amberclassic-150/releases) to your Downloads folder.
2. Open a terminal and run this command:

   ```
   sh ~/Downloads/Amberline-150-Player-<version>-linux.sh
   ```

   The first run downloads about 1.3 GB and takes several minutes.
3. Go back to the invite page and choose **Join**. Allow the browser to open the player.
4. Continue in the player's window, as on Windows.

If nothing happens after step 3, run the command from step 2 again, then choose **Join**.

## What is downloaded, and from where

The versions are the pinned versions in the script. The AppImage holds the player and umu-launcher itself and downloads the rest.

- **The player** for the invite's release, from that release's page on GitHub. The script checks its SHA-256 before it runs.
- **umu-launcher**, which starts the Windows programs: [github.com/Open-Wine-Components/umu-launcher](https://github.com/Open-Wine-Components/umu-launcher).
- **GE-Proton**, a build of Wine: [github.com/GloriousEggroll/proton-ge-custom](https://github.com/GloriousEggroll/proton-ge-custom/releases).
- **The Steam Linux Runtime**, a set of Linux libraries. umu-launcher fetches it from Valve's servers on the first run.
- **Microsoft's DirectX June 2010 redistributable**, which the game needs for its text and icons. winetricks fetches it from
  Microsoft on your PC. Amberline does not include it.

The client zip is not changed.

## Where the files go

- The player and its Windows files: `~/.local/share/amberline-150` (the 1.0.0.132 server uses `~/.local/share/amberline-132`; both
  can be installed side by side).
- Menu entries and the desktop icon for each server, and the link handler that opens the invite.
- The setup file (the script or the AppImage) stays in your Downloads folder.

## Removing it

Run this command:

```
sh ~/.local/share/amberline-150/kit.sh --uninstall
```

The command asks first and shows how much space it will free. It removes the Windows files, including the game files, the
downloads, the menu entries and the link handler. The client zip you used stays where it is.

## Sending logs

Run this command:

```
sh ~/.local/share/amberline-150/kit.sh --collect-logs
```

It puts one zip file in your Downloads folder. The zip holds the logs of the script, the player and the game. It replaces the
host's address with the word "server". Send that one file to the person who invited you.

## Known limits

- The frame rate and the sound are not yet confirmed on a real Linux desktop.
- The 2011 launcher, the AIR client and the game run under Wine. Some things may behave differently from Windows.
- The invite link may not open the player in every browser yet.
