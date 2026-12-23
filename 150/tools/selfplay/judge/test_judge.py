#!/usr/bin/env python3
"""
Checks of judge.py:  python3 test_judge.py <a kept game .json.gz>...
1. What a team could not know changes nothing in what its judge is told (each such number is scrambled, and the result compared).
2. On made-up games whose true chances are known, the chances it announces come true, and the games of one draw never sit on both sides of the check.
"""
import copy, sys
import numpy as np
import judge


def scrambled(game, us, random):
    """The same game with everything `us` could not know replaced by nonsense."""
    them = 'Chaos' if us == 'Order' else 'Order'
    other = copy.copy(game)
    other.rows = game.rows.copy()

    def spoil(name, where):
        column = other.rows[:, game.at[name]]
        column[where] = random.uniform(0.1, 0.9, where.sum()) if name.endswith(('hp', 'mana')) else random.integers(1, 9000, where.sum())

    always = np.ones(len(game.rows), bool)
    for h in game.heroes(them):
        hidden = game.col(f'{h}:seen') == 0.0
        for field in ('x', 'z', 'hp', 'mana', 'level', 'cs'):
            spoil(f'{h}:{field}', hidden)
        for field in ('gold', 'purse', 'errand', 'target'):
            spoil(f'{h}:{field}', always)
        for slot in range(1, 10):
            if f'{h}:item{slot}' in game.at:
                spoil(f'{h}:item{slot}', hidden)
    if game.format >= 2:
        for kind, _, _, prefix in game.structures(them):
            spoil(f'{prefix}:hp', (game.col(f'{prefix}:seen') == 0.0) & (game.col(f'{prefix}:hp') > 0.0))
        for lane in 'LCR':
            for field in ('count', 'x', 'z'):
                spoil(f'{them}:wave{lane}:{field}', always)
        saw = 'SeenByOrder' if us == 'Order' else 'SeenByChaos'
        other.epics = [e for e in game.epics if e['Team'] == us or e[saw]]
    spoil('dragon', always)
    spoil('baron', always)
    return other


def blind(paths):
    random = np.random.default_rng(5)
    for path in paths:
        game = judge.Game(path)
        for us in ('Order', 'Chaos'):
            for rich in {False, game.format >= 2}:
                names, told = judge.features(game, us, 'team', rich)
                _, again = judge.features(scrambled(game, us, random), us, 'team', rich)
                if rich or game.format == 1:
                    leaks = [n for n, a, b in zip(names, told.T, again.T) if not np.array_equal(a, b)]
                    assert not leaks, f'{path}, {us}: told what the team could not know: {leaks}'
                assert np.isfinite(told).all()
            _, all_seen = judge.features(game, us, 'full', game.format >= 2)
            _, changed = judge.features(scrambled(game, us, random), us, 'full', game.format >= 2)
            assert not np.array_equal(all_seen, changed), 'the scrambling changes nothing: this check checks nothing'
    print(f'{len(paths)} games: no number of the team\'s judge moves when what it could not know does')


def honest():
    """600 made-up draws of two games: a lead drifts at random, and the winner is drawn from the lead at each game's end."""
    random = np.random.default_rng(6)
    xs, won, weight, group = [], [], [], []
    for draw in range(600):
        for _ in range(2):
            lead = np.cumsum(random.normal(0.0, 0.25, 60))
            won_it = float(random.random() < judge.squash(lead[-1]))
            for side in (1.0, -1.0):
                xs.append(np.array([side * lead, random.normal(size=60), np.arange(60.0)]).T)
                won.append(np.full(60, won_it if side > 0 else 1.0 - won_it))
                weight.append(np.full(60, 1 / 60))
                group.append(np.full(60, f'made/{draw}', dtype=object))
    x, won, weight, group = (np.concatenate(v) for v in (xs, won, weight, group))
    fold = np.array([judge.fold_of(d, 5) for d in group])
    test, hold = fold == 0, fold == 1
    rest = ~test & ~hold
    assert not set(group[test]) & set(group[rest]) and not set(group[hold]) & set(group[test])
    net, _ = judge.learn((x[rest], won[rest], weight[rest]), (x[hold], won[hold], weight[hold]), (16,), random, 40)
    net.temperature = judge.temper(net.raw(x[hold]), won[hold], weight[hold])
    said = net.chance(x[test])
    rows = judge.table(said, won[test], weight[test], group[test], None)
    off = judge.gap(rows)
    loss = judge.loss_of(said, won[test], weight[test])
    assert off < 0.06, f'the chances do not come true: {rows}'
    assert loss < 0.62, f'it learned nothing: {loss}'
    print(f'made-up games: mean gap between said and come true {100 * off:.1f} points, log loss {loss:.3f} (0.693 knows nothing)')


if __name__ == '__main__':
    honest()
    if sys.argv[1:]:
        blind(sys.argv[1:])
