# Self-play: comparing and tuning the bots' settings

Two versions of the bots' settings (`BotTuning`) play complete headless matches against each other. Code: `src/Amberline.Tools/Diagnostics/SelfPlay*.cs`. Checks: `tools.selfplay-*`.

## Setup

1. The .NET SDK, the game data with the server's scripts (`GAME_DATA_ROOT`) and `AMBERLINE_AUTHORED_SCRIPTS=<repo>/150/scripts`.
2. `sh 150/tools/selfplay/setup.sh <game data> <1.0.0.150 exe> /tmp/exehost`, then the `export` line it prints. Without the client's movement code the units move differently from the live server, so the tool refuses to judge.
3. Build with `-p:IncludeSourceRevisionInInformationalVersion=false`. Otherwise every commit changes the build's id and the journal's games are played again.

## Which of two profiles is better

    Amberline.Tools match duel --mode aram --a hard --b easy --journal games.jsonl

- Modes: `rift`, `treeline`, `oldtreeline`, `aram`, `dominion`.
- `--bot-tuning file.json` adds profiles, for example `{"profiles":{"old":{"base":"hard","TeamMind":false}}}`.
- By default it plays until the answer is clear, at most 60 pairs. `--pairs 20` plays exactly 20 and gives a 95 % interval.
- The server's scripts are copied at the start of a run, so the checkout may move on while it plays.
- Quote the last two lines only. The pairs printed before them are partial.

The same seed does not give the same match in two builds, or with and without a tuning file, even when no setting differs: the order of some collections follows the runtime's object hash codes, and one extra object created at the start changes it. Compare series, never one match.

It compares settings, not builds: both sides run the same code. To compare new logic with old, keep the old behind a setting, as `TeamMind` does.

## Tuning

    Amberline.Tools match tune --mode aram --settings TeamEngage,TeamKeep,TeamLeave,TeamStay,TeamJoin --journal games.jsonl

1. Pairs of versions on either side of the current settings meet. A regression on the results says which way each setting should go.
2. The new settings play the current ones on fresh draws. They stay only if a sequential test (5 % risk) finds them better.
3. It repeats, more finely after each refusal, and stops after two refusals at the finest step or after `--rounds`.
4. The final settings play the starting ones on 40 pairs of control draws that the search never used. The whole 95 % interval must be above zero.
5. The final and the starting settings each play the same control draws against bots without the team's mind. The final ones must not do worse there.
6. Settings that pass both are printed as `CONFIRMED`. `--write bots-tuning.json` then saves them under `"hard@aram"`.

`CONFIRMED` means that the settings win, not that they are good play. Before keeping a value, write down what it changes in a real situation and whether a good player would do the same. A value that wins by using a fault of our own bots is worth nothing against a person: drop it, or report the fault.

Killed? Run the same command again: finished games come from the journal.

A setting can be tuned if its field in `BotTuning.cs` has `[Tunable(min, max)]`. Never mark what makes a bot human: sight, reaction, clicks, dodging, aim, mistakes.

## What the columns count

- A **pair** is one draw (seed and champions) played twice with the sides swapped.
- **kills**: the champions' kills.
- **structures**: the other side's turrets and inhibitors down at the end, whoever destroyed them. The older `towers_taken` counts only those a champion finished.
- **cap**: not over at the time limit. Worth at most half a point, for the side ahead.
- **score**: 0.75 to 1 for a win, by the lead in gold and structures at the end; the opposite for a loss.

## The program for the owner's PC (`programme/`)

A window over `match duel`: choose the map, two versions and a duration or a count, follow the score, stop, prepare a zip to send.
To install it, copy `Parties-robots.cmd`, `MODE-EMPLOI.txt` and `programme/` (the two `.ps1`) into one folder, next to a
`reglages.json` made from `reglages.exemple.json`. `moteur.ps1` holds the logic, `fenetre.ps1` the Windows window, `console.ps1` the same in a terminal (SteamOS, started by
`lancer.sh` / `Parties-robots.desktop` with `reglages-steamos.json` and `MODE-EMPLOI-STEAMOS.txt`; the package adds a self-contained
publish of `Amberline.Tools`, PowerShell, exehost, the scripts and the game data, which never go in the repository).
The address of the page to open after "Préparer l'envoi" is set only in the local `reglages.json`, never in the repository.

## The window program (`app/`)

The same job as `programme/` as a real application (Avalonia, .NET 10, one code for Windows and Linux), plus the loop of the work folder
(follow, stop through the `stop` file, resume through `REPRENDRE les parties`) and watching a match (`match watch`). It reads the same
`reglages.json`, kept next to it, with an optional block for watching:

    "regarder": { "outil": "<build of the tool that has match watch>/Amberline.Tools.dll", "client": "<folder of 'League of Legends.exe'>",
                  "dossier": "<where watched matches are kept>", "environnement": { "AMBERLINE_AUTHORED_SCRIPTS": "<that build's scripts>" } }

Build one file for Windows, from any system (use `linux-x64` for SteamOS):

    AVALONIA_TELEMETRY_OPTOUT=1 dotnet publish 150/tools/selfplay/app -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true

`Theme.cs` holds the look, after the 2012 client. Portraits and splash arts are read at run time from `..\air\assets` beside the client folder named in `reglages.json`; they are never
shipped, and without them names are shown instead.

`champions.txt` is the list of `ChampionCatalog`'s playable champions with their role, which fills the places left empty: update it when that list changes. Watching is offered on Windows only:
the client has not been tried under Proton on the consoles. Not yet done for SteamOS: asking the machine number, keeping the console awake.

### Generations (`generations.json`, `app/Generations.cs`)

The program names the robots by generation, from the `generations.json` at the root of the robots package (or, for the builds of `reglages.json`, beside the program): `robots`
is the generation of the package's own code, `reglages` the generation of a profile in that code, `constructions` the build folders of the loop's queue and commits,
`change` the sentence shown. `niveaux` holds the settings that make this code play an earlier generation again: add it only once games with the same
seed end the same as with that generation's own build. A new generation: raise `robots`, add its entry, and give the one before it `niveaux` if its settings can be brought back.

### Updates (`Update.cs`, `publier.ps1`)

The program looks at start, then every 3 hours, at `manifeste.json` under `mise_a_jour` (reglages.json; default
`https://files.amberclassic.dev/parties-robots/`, "" for none). It takes only what the manifest lists with a higher number, when the manifest's
signature matches the public key built in (`cle-publique.pem`; while that file is empty there is no update) and each package matches its size
and SHA-256. Kept under `maj/`: the new version and the one before. A series keeps the robots it began with. The software replaces itself
when the window is closed (the old file stays as `PartiesRobots.ancien`). The judge is only downloaded: no robot reads it yet. The loop of
the work folder is not touched: it plays the builds its `queue.txt` names.

To publish: `publier.ps1 cle` once, commit `cle-publique.pem` (never the private key), build, then `publier.ps1 publier` (its header lists
the arguments; `-NumeroLogiciel` must equal `Update.Build`). Copy the packages to the server first, `manifeste.json` and its `.sig` last,
and keep that manifest for the next `-Precedent`.
