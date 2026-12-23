# The judge of a match

`judge.py` learns, from the games `match simulate --keep` wrote, how likely each team is to win at any moment. It needs Python 3 and numpy, nothing else.
Nothing uses the judge yet: the tool writes a file of numbers and says how far they can be trusted.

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
