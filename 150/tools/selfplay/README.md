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
- Quote the last two lines only. The pairs printed before them are partial.

It compares settings, not builds: both sides run the same code. To compare new logic with old, keep the old behind a setting, as `TeamMind` does.

## Tuning

    Amberline.Tools match tune --mode aram --settings TeamEngage,TeamKeep,TeamLeave,TeamStay,TeamJoin --journal games.jsonl

1. Pairs of versions on either side of the current settings meet. A regression on the results says which way each setting should go.
2. The new settings play the current ones on fresh draws. They stay only if a sequential test (5 % risk) finds them better.
3. It repeats, more finely after each refusal, and stops after two refusals at the finest step or after `--rounds`.
4. The final settings play the starting ones on 40 pairs of control draws that the search never used. They are printed as `CONFIRMED` only if the whole 95 % interval is above zero. `--write bots-tuning.json` then saves them under `"hard@aram"`.

Killed? Run the same command again: finished games come from the journal.

A setting can be tuned if its field in `BotTuning.cs` has `[Tunable(min, max)]`. Never mark what makes a bot human: sight, reaction, clicks, dodging, aim, mistakes.

## What the columns count

- A **pair** is one draw (seed and champions) played twice with the sides swapped.
- **kills**: the champions' kills.
- **structures**: the other side's turrets and inhibitors down at the end, whoever destroyed them. The older `towers_taken` counts only those a champion finished.
- **cap**: not over at the time limit. Worth at most half a point, for the side ahead.
- **score**: 0.75 to 1 for a win, by the lead in gold and structures at the end; the opposite for a loss.
