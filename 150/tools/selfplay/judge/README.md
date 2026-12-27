# Learning from the bots' own games

| | |
|---|---|
| `judge.py` | who is going to win, at any moment (below) |
| `limits.py` | what keeps it from knowing sooner |
| `advise.py` | which team decision adds to the chance to win |
| `evolve.py` | what each of the bots' settings is worth, all at once, from who won |
| `cycle.py` | all of it, round after round, alone |

# The judge of a match

`judge.py` learns, from the games `match simulate --keep` wrote, how likely each team is to win at any moment. It needs Python 3 and numpy, nothing else.
In a match nothing uses the judge: the tool writes a file of numbers and says how far they can be trusted.

    python3 judge.py check <folder>...                       what the games hold
    python3 judge.py train <folder>... --out judge.json      learns, then measures itself on games it has not seen
    python3 judge.py show judge.json <game.json.gz>          its word on one game, minute by minute
    python3 test_judge.py <game.json.gz>...                  the checks: it is told nothing the team could not know, and its chances come true

## No cheating

The default view, `team`, is told only what that team could know. An enemy hero's level, minions, items, health and place are those of the last time the team
saw him; an enemy wave counts where it was seen; an enemy structure's fall is known to all, its health only in sight. Kills, deaths and the time a dead enemy
stays away are on the scoreboard. `test_judge.py` scrambles all the rest and checks that nothing changes.

`--view full` is told both teams' truth. It is for training only; its file says `"fair_in_a_match": false`, and whatever loads a judge in a match must refuse it.

## What the figures mean

- Every game is judged by a network that never saw it. The games of one draw (same seed and champions, sides swapped) always stay together, and a draw keeps its
  place when more games come in.
- **log loss**: the usual measure of announced chances; 0.693 knows nothing, lower is better.
- **said and come true**: of the times it said about 70 %, how often that team won.
- It is compared with the true gold lead (which no team knows exactly) and with the scoreboard (kills and turrets).
- Intervals are 95 %, over the draws: the moments of one game are not many proofs but one.
- Games without a winner at the time limit are left out, and counted.

It learns how the bots' games end. If the bots change much, or people play, its chances have to be measured again.

## The formats of the kept games

A file without `format` is format 1. Format 2 adds the heroes' assists and items, the items' prices, who slew Dragon, Baron and Vilemaw and which team saw it,
what each team saw of the other's waves and structures, and the names of the two sides' settings (`a`, `b`). `train` reads both: with some of format 1 it uses
what both hold (a wave of format 1 counts only near something of the team's own). `--format 2` leaves the old games out and uses everything.

# Which decision is good

The judge cannot say it: teams that are ahead go for Baron, so going for Baron looks good. In games played to learn from, a lot now and then chooses instead of
the rules, and the kept game tells it under `choices`: `Columns` (the facts of an option) and `Rows`, each with `Team`, `Time`, `Drawn` (a lot was
drawn), `Options`, `Chosen` and `Would` (what the rules would have done; -1: stay in the lanes) and `Probs`, the chance staying and each option had. A decision where a lot could
have fallen counts whether it fell or not; one where only one thing could happen teaches nothing. Games cut by the time limit count too, up to the judge's last word:
leaving them out would flatter the decisions that end games.

    python3 advise.py need <folder>... --judge judge.json                    how many such decisions it takes
    python3 advise.py learn <folder>... --judge judge.json --out advice.json learns, and says what following it would gain on draws it has not seen
    python3 test_advise.py                                                   the checks, on made-up decisions whose worth is known

`advice.json`: `features` (names out of `Columns`), `mean`, `scale`, `clip`, `layers` (`weights` inputs x outputs, `bias`, `relu`). For an option's facts x:
clip((x - mean) / scale), then each layer x * weights + bias, and max(0, .) where `relu` is true. The number that comes out is what the option adds to staying in
the lanes, as a share of the chance to win. `doubt`, in the same measure: how far off that number usually is. The rules stand where it says less than that against them, so
that the bots do not give up a thing for good, or do one thing only, on a guess.

A lot is held until what it chose can be done (30 to 120 seconds), and its worth is read after 150: a Baron takes some 50 seconds to walk to and kill, and what was
given up half way or judged too early only shows the cost. `learn` also tells what each kind was worth by the time it is asked.

# What the settings are worth

`advise.py` can only learn between choices the rules offer, and in 1,198 games after Gen 5 it found nothing better. `evolve.py` changes the bots themselves: every
play setting that does something on the map, here the Rift (those marked `[Tunable]` in `BotTuning.cs`: when to press a structure, to fight, to go home, to take Baron) and eleven leanings laid over the learned
advice (more or less of Dragon, of the middle lane, of bold choices). None of them touches what keeps a bot human: sight, reaction, clicks, aim, dodging, mistakes.

Two versions meet, sides swapped, on a draw never used before: in one, each setting is a step above the center or below it, by lot; in the other, a step the other way.
Only the score of the two games counts, so nothing that merely looks good is learned. Every pair speaks of all the settings at once; `Belief` weighs what each
one is worth against what chance alone would show, and says how sure it is. The next versions stand about the place believed best.

    python3 evolve.py tell <folder>/<loop>       what is believed of each setting
    python3 test_evolve.py                       the checks, on made-up bots whose best settings are known

How many games it takes depends on how much better the settings can make the bots, which only real games tell. `evolve.py plan` plays the whole loop on made-up bots
(97 settings, score between -1 and 1, 32 runs): after 2,000 games, trials' duels included, it had found 0.65 where the best settings are worth 1.00, 0.21 where they are worth 0.50, 0.01 where
they are worth 0.20, and kept nothing better or worse where nothing is to be had.

# Round after round

    python3 cycle.py run <folder> --tool <Amberline.Tools.dll>
    python3 cycle.py tell <folder>
    python3 test_cycle.py

In `loop.ps1` it is one line of the queue: `learn | <build> | run <python> <path>/cycle.py run <folder> --one --tool {tool} --jobs {jobs} | forever`.

A round plays 75 pairs (`--pairs`), learns, and the version believed best is its trial: it meets the best in a duel on new draws, which ends as soon as the trial is proven better or
better by 0.15 (`--trial-edge`) has become unlikely, after 200 pairs at most. A trial no better than the best wins about once in a hundred (`--risk`); one better by 0.15 wins six times in seven.
On the made-up bots a duel took 80 to 120 games on average. Won or lost, its games are lessons like the others, and the next round goes on from there.

`lessons.jsonl` holds every pair, `settings.json` the settings and where the best has them, `round-NNN/settings.txt` what was believed then. `state.json` tells the trials under `trials`:
`number`, `round`, `time`, `games` (played for it, `aim` is how many there will be), `against`, `state` (`duel`, then `control` against the bots of the start, then `won` or `lost`), `duel` and `control` (`won`,
`lost`, `open` games), `gen` (the name it won), `profile` (all its settings) and `journal` (a line for each game of the duel, written as it ends).
A version kept writes `gen-N.json` (its advice) and `gen-N-profile.json` (all its settings, to play it elsewhere).

`--mode treeline`, `aram`, `dominion` or `oldtreeline` learns another map: in a folder of its own (it refuses the folder of another map), from the settings `--profile` holds (one
of those of `../maps.json`, alone in a file, with `"base": "hard"`). `ELSEWHERE` in `evolve.py` leaves out what does nothing there, read out of the bots' code: 66 settings are left on the
Twisted Treeline, 68 on the old one, 43 in the Proving Grounds, 49 on the Crystal Scar. There is no advice to begin with, so no leanings, and `best` stays empty in `state.json`: a version
kept is `name` and `profile`, and `gen-N-profile.json` alone. It is called Version 1, Version 2...; the generations are the Rift's. The first one kept has just beaten the bots of the start, so
it meets them no second time. `--learn decisions` works on the Rift and the Treelines only: the other two have no such choices.

`--learn decisions` goes back to the judge and `advise.py`. A round begun the other way is closed as it stands; its games stay.

When the bots themselves change: `--profile <file.json>` holds their new settings (in the queue, where a JSON text would lose its quotes), and `--since <round>` leaves out the
games played before (`--learn decisions` only). The tool may change between two rounds; pairs of another build count half.

Play, learn, duel; a new version becomes the best, and takes the next number (Gen 5, Gen 6...), only when it wins. Gen 1: the bots online in 0.1.31; Gen 2: the
first rework; Gen 3: b81096a5; Gen 4: 3dab6433. However rarely, one can win its duel by luck, so each new best
also meets the bots of the very start. A file named `stop` in the folder ends it; the same command goes on.
