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
- `maps.json` holds, for each map but the Rift, the hard bots online and the ones to try against them, for example `--mode aram --a new-aram --b online-aram`.
- By default it plays until the answer is clear, at most 60 pairs (`--most`). `--pairs 20` plays exactly 20 and gives a 95 % interval.
- The server's scripts are copied at the start of a run, so the checkout may move on while it plays.
- Quote the last two lines only. The pairs printed before them are partial.

The same seed does not give the same match in two builds, or with and without a tuning file, even when no setting differs: a bot decides whether it dodges a shot by the shot's id, and while the caster winds up that id is a runtime object hash code (`BrainSeats.Observe`), so one more or one fewer object hashed before it changes the dodge. Compare series, never one match.

A change that must not alter the game (speed, for example) can still be proved: keep the objects hashed on the match's thread the same, and play the same seeds with `match` on both builds. `bots-report.json`, `bot-report.csv`, `minion-fates.csv` and `structure-damage.csv` must be byte for byte the same.

It compares settings, not builds: both sides run the same code. To compare new logic with old, keep the old behind a setting, as `TeamMind` does.

## Seeing a match in the game

    Amberline.Tools match watch --client <folder of "League of Legends.exe"> --mode rift --a hard --b hard

Plays one match of bots and shows it in the 1.0.0.150 client as a spectator, from 0:00, at real speed. The client opens once the first half minute is
computed; the rest is computed while you watch, several times faster than real speed. On a PC too busy for twice real speed the client opens later, when enough
is computed to watch without a break. Same modes and profiles as
`duel`, `--bot-tuning` too; `--roster` picks the champions, `--seed` the draw. It says how far the computing is, never who won. The program ends when the
game is closed. Exit: 0 watched, 1 usage, 3 the match or the client failed.

- The match is kept in `--folder` (a temporary one by default, printed at the start). `match watch --client <folder> --again <that folder>` shows it again at once,
  if the computing was over when the game was closed.
- `--from 20` starts at the 20th minute, once those 20 minutes are computed.
- The last panel says VICTORY whichever side won, as the client does on Riot's own 2012 spectator recordings; its button closes the game.
- The client cannot jump back or play faster than real speed: the stream has no keyframes, and the client is where it takes the live match to be. Its pause works
  as in any spectated match.
- `--client none` prints the launch line instead of opening the game.

## Series of whole matches

    match simulate --mode rift --a hard --b old --pairs 32 --bot-tuning 150/tools/selfplay/old.json --keep <folder>

`simulate` plays whole matches and says, for each side: who won, how long they took, how much the games differ, how the team plays together (aims reached,
players there at the same time) and whether anything was used that a player could not know. `old` is the bots as they were before the rework (the same build,
without what the Rift adds); `gen1` those of the 0.1.31 release, move for move on the Rift: `old` has five later corrections (purchases, spells,
turrets that pierce armor, the Baron buff). Play `gen1` on `rift` only. The fair play part does not check gold or paths. `--keep` writes every game in numbers, to learn from. `judge/` learns from them who is
going to win, and which team decisions help. `--fork-at 600 --fork 2` plays the same games up to that second, then with other rolls: how often forks end alike says
how much was settled by then.

`look.ps1` reads the kept games of a series and says where the two sides differ. `ablations.json` holds profiles to
play against with the same seeds: the bots before the rework (`old`; `fairold` without what a player could not know), the reworked ones with a held team aim
(`aim`; `first` never turns from it), and without a person's attention, without styles, without both (`plain`).

A kept game also holds `choices`: every forty seconds of the match, what each team could go for (`Options`, one number for each of `Columns`), what the
rules would take (`Would`, -1 for staying in the lanes), what was taken (`Chosen`), whether it was drawn (`Drawn`) and with which chances (`Probs`, staying
first). `Lots` is the share drawn (`learn.json`; never in a match with players), `Advice` the file of what was learned from them (`judge/README.md`).

`match knobs --mode rift --base hard` lists the settings that can be learned, with their ranges and values. `match meet --mode rift --meetings N --results out.jsonl
--bot-tuning file.json` plays profile `0a` against `0b`, `1a` against `1b`..., one pair of games each on a draw of its own: that is how `judge/evolve.py` tries many settings at once.

`linux/` is the same for a Linux computer (made for Bazzite, also a server without a screen) as one file to run: `paquet.sh` builds it, `robots.py` plays the
series of `file.txt` and then learns round after round (`judge/cycle.py`), in the background. `app/` is the window over it (`fenetre.sh`), `robots.sh` the same
in a terminal; `jeu.py` installs the game client and runs it with Proton, for `match watch` (`AMBERLINE_WATCH_LAUNCHER` names what starts the client in its place).

`loop.ps1` plays a list of series unattended on a Windows machine, in one folder; its header says how.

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
