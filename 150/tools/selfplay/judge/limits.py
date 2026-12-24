#!/usr/bin/env python3
"""
What keeps the judge from knowing sooner who will win?

    limits.py <folder>... [--until 15]      learns the same thing in several ways on the same games and compares them on games none of them saw

It answers four questions, for the first minutes and for the rest:
    the model    does another shape, or one taught on the first minutes only, do better?
    the numbers  does knowing more (each lane, the champions, which bots play, the other team's truth) help?
    the games    does it still get better with more draws, or more games of the same draws?
    the chance   with the same ten champions on the same sides, does the same side win again?
And it measures how far the judge's word moves within a minute or two: the noise a lesson about a decision has to be read through.
"""
import argparse, collections, itertools, math, time
import numpy as np
import judge

ROLES = ('top', 'jungle', 'mid', 'marksman', 'support')


def more(game, us, names, x):
    """Numbers the judge does not have, by family: a list of (family, name, values)."""
    them = 'Chaos' if us == 'Order' else 'Order'
    ours, theirs = game.heroes(us), game.heroes(them)
    n, out = len(game.rows), []
    seen = [game.col(f'{h}:seen') > 0.0 for h in theirs]
    for i, (a, b) in enumerate(zip(ours, theirs)):
        # Lane by lane, as the team knows it: the scoreboard's kills and deaths, and the other's level and minions as last seen.
        for field in ('kills', 'deaths'):
            out.append(('lanes', f'{ROLES[i]}_{field}', game.col(f'{a}:{field}') - game.col(f'{b}:{field}')))
        for field, start in (('level', 1.0), ('cs', 0.0)):
            out.append(('lanes', f'{ROLES[i]}_{field}', game.col(f'{a}:{field}') - judge.last_seen(game.col(f'{b}:{field}'), seen[i], start)))
        out.append(('truth', f'{ROLES[i]}_gold', (game.col(f'{a}:gold') - game.col(f'{b}:gold')) / 1000.0))
    # Which way it is going: the scoreboard now against two minutes ago.
    for name in ('kill_lead', 'turret_lead', 'gold_us', 'level_lead'):
        v = x[:, names.index(name)]
        out.append(('trend', f'{name}_trend', v - np.concatenate([np.full(min(24, n), v[0]), v[:-24]])[:n]))
    return out


def known_before(game, us):
    """What is settled before the first minute: the champions, and which bots play each side."""
    side, other = (0, 1) if us == 'Order' else (1, 0)
    champions = {h.split(':')[1]: s for team, s in ((us, 1.0), ('Chaos' if us == 'Order' else 'Order', -1.0)) for h in game.heroes(team)}
    return champions, (str(game.sides[side]), str(game.sides[other]))


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('folders', nargs='+')
    parser.add_argument('--mode', default='rift')
    parser.add_argument('--until', type=float, default=15.0, help='the first minutes end here')
    parser.add_argument('--every', type=int, default=4)
    parser.add_argument('--folds', type=int, default=5)
    args = parser.parse_args()
    started = time.time()
    games = [g for g in judge.load(args.folders, args.mode) if g.winner is not None and len(g.rows) >= 12]
    random = np.random.default_rng(7)

    # ---- Everything at once, one row in `every` ----
    base, full, extra, won, minute, group, gid, prior, plays = [], [], collections.defaultdict(list), [], [], [], [], [], []
    names = full_names = None
    for i, game in enumerate(games):
        for us in ('Order', 'Chaos'):
            names, x = judge.features(game, us, 'team', False)
            full_names, f = judge.features(game, us, 'full', False)
            keep = slice(0, None, args.every)
            base.append(x[keep]); full.append(f[keep])
            for family, name, values in more(game, us, names, x):
                extra[family, name].append(values[keep])
            size = len(base[-1])
            won.append(np.full(size, float(game.winner == us))); minute.append(game.col('time')[keep] / 60.0)
            group.append(np.full(size, game.draw, dtype=object)); gid.append(np.full(size, 2 * i + (us == 'Chaos')))
            prior.append(known_before(game, us))
    base, full = np.concatenate(base), np.concatenate(full)
    extra = {k: np.concatenate(v) for k, v in extra.items()}
    won, minute, group, gid = (np.concatenate(v) for v in (won, minute, group, gid))
    champions = sorted({c for p in prior for c in p[0]})
    settings = sorted({s for p in prior for s in p[1]})
    champ = np.array([[p[0].get(c, 0.0) for c in champions] for p in prior])[gid]
    plays = np.array([[(p[1][0] == s) - float(p[1][1] == s) for s in settings] for p in prior])[gid]
    family = lambda name: np.array([v for (f, _), v in extra.items() if f == name]).T
    draws = np.array(sorted(set(group)))
    fold_of = {d: judge.fold_of(d, args.folds) for d in draws}
    fold = np.array([fold_of[d] for d in group])
    early = minute < args.until
    print(f'{len(games)} games of {len(draws)} draws, {len(champions)} champions, settings {", ".join(settings)}; {len(base)} moments, {early.sum()} before {args.until:g} min; {time.time() - started:.0f} s to read')

    def share(rows):
        """Every game weighs the same within the rows asked for."""
        count = np.bincount(gid[rows], minlength=gid.max() + 1)
        return 1.0 / np.maximum(count[gid], 1)

    def tried(x, layers, rows, draws_kept=None, games_a_draw=None, decay=1e-3):
        """The chances given to `rows` by networks that saw none of their draws."""
        weight, said = share(rows), np.full(len(x), np.nan)
        allowed = np.ones(len(x), bool)
        if games_a_draw is not None:
            some = set()
            for d in draws:
                here = np.unique(gid[group == d] // 2)
                some.update(random.permutation(here)[:games_a_draw])
            allowed &= np.isin(gid // 2, list(some))
        for k in range(args.folds):
            test, hold = rows & (fold == k), rows & (fold == (k + 1) % args.folds)
            rest = rows & (fold != k) & (fold != (k + 1) % args.folds)
            if draws_kept is not None:
                left = [d for d in draws if fold_of[d] not in (k, (k + 1) % args.folds)]
                some = random.permutation(left)[:max(2, round(draws_kept * len(left)))]
                rest &= np.isin(group.astype(str), [str(d) for d in some])
            rest, held = rest & allowed, hold & allowed
            net, _ = judge.learn((x[rest], won[rest], weight[rest]), (x[held], won[held], weight[held]), layers, np.random.default_rng(1), 40, decay=decay, patience=4)
            net.temperature = judge.temper(net.raw(x[held]), won[held], weight[held])
            said[test] = net.chance(x[test])
        return said

    spans = [(0.0, 5.0), (5.0, 10.0), (10.0, args.until), (args.until, 20.0), (20.0, 99.0)]
    spans = [s for s in spans if s[0] < s[1]]
    everything = np.ones(len(base), bool)

    def tell(what, said, against=None):
        cells = []
        for low, high in spans:
            rows = (minute >= low) & (minute < high) & ~np.isnan(said)
            if not rows.any():
                cells.append(' ' * 13)
                continue
            w = share(rows)[rows]
            cells.append(f'{judge.loss_of(said[rows], won[rows], w):.3f} {100 * (w * ((said[rows] > 0.5) == (won[rows] > 0.5))).sum() / w.sum():3.0f} %')
        line = f'  {what:46}' + '   '.join(f'{c:11}' for c in cells)
        if against is not None:
            rows = early & ~np.isnan(said) & ~np.isnan(against)
            w = share(rows)[rows]
            better = judge.each_loss(against[rows], won[rows]) - judge.each_loss(said[rows], won[rows])
            low, high = judge.between(better, group[rows], w, np.random.default_rng(2))
            line += f'   {(better * w).sum() / w.sum():+.4f} ({low:+.4f} to {high:+.4f}) ' + ('BETTER' if low > 0 else 'worse' if high < 0 else '')
        print(line + f'   [{time.time() - started:.0f} s]', flush=True)

    print('\nLog loss and how often the winner is named, by minutes; last, what it gains on the judge before ' + f'{args.until:g} min (95 %, over the draws)')
    print(' ' * 48 + '   '.join(f'{f"{a:g}-{b:g}":11}' for a, b in spans))
    now = tried(base, (48, 24), everything)
    tell('the judge as it is', now)
    print(' the model')
    sooner = tried(base, (), early)
    tell('first minutes only, weighted sum', sooner, now)
    tell('first minutes only, weighted sum, held tighter', tried(base, (), early, decay=3e-2), now)
    tell('first minutes only, network 32', tried(base, (32,), early), now)
    tell('first minutes only, network 32, held tighter', tried(base, (32,), early, decay=3e-2), now)
    print(' the numbers (first minutes only, weighted sum held tighter)')
    tight = tried(base, (), early, decay=3e-2)
    for what, x in (('+ lane by lane', np.hstack([base, family('lanes')])), ('+ which way it is going', np.hstack([base, family('trend')])),
                    ('+ the champions', np.hstack([base, champ])), ('+ which bots play', np.hstack([base, plays])),
                    ('the other team\'s truth', full), ('the truth, lane by lane, champions and bots', np.hstack([full, family('lanes'), family('truth'), champ, plays]))):
        tell(what, tried(x, (), early, decay=3e-2), tight)
    print(' the games (against all of them)')
    for part in (0.25, 0.5, 0.75):
        tell(f'{100 * part:.0f} % of the draws', tried(base, (48, 24), everything, draws_kept=part), now)
    for count in (2, 6):
        tell(f'{count} games a draw', tried(base, (48, 24), everything, games_a_draw=count), now)

    # ---- The chance: the same ten champions on the same sides, played by nearly the same bots ----
    print('\nThe same draw again')
    by = collections.defaultdict(list)
    for game in games:
        by[game.draw].append(game)
    pairs = lambda some: [(a.winner == b.winner) for a, b in itertools.combinations(some, 2)]
    alike = [np.mean(pairs(v)) for v in by.values() if len(v) >= 2]
    size = [len(v) for v in by.values() if len(v) >= 2]
    picks = random.integers(0, len(alike), (2000, len(alike)))
    means = np.array(alike)[picks].mean(1)
    print(f'  two games of a draw have the same winning side {100 * np.mean(alike):.0f} % of the time ({100 * np.percentile(means, 2.5):.0f} to {100 * np.percentile(means, 97.5):.0f}), {len(alike)} draws of {np.mean(size):.0f} games; 50 % would be pure chance')
    # E[p squared + (1 - p) squared] = alike, so the least possible mean of p (1 - p) follows.
    print(f'  so, knowing each draw\'s true chances, the mean square error before the match could be {(1 - np.mean(alike)) / 2:.3f} at best (0.250 = knows nothing)')

    print('\nThe mean square error of the judge, to compare with what chance leaves (by minutes)')
    for low, high in spans:
        rows = (minute >= low) & (minute < high)
        w = share(rows)[rows]
        print(f'  {low:g}-{high:g}: {((now[rows] - won[rows]) ** 2 * w).sum() / w.sum():.3f}')

    print('\nHow far the judge\'s word moves (standard deviation, in points of chance), and what is left to the end')
    step = 5.0 * args.every
    for low, high in spans:
        cells = []
        for ahead in (60.0, 90.0, 120.0):
            jump = round(ahead / step)
            same = gid[jump:] == gid[:-jump]
            rows = same & (minute[:-jump] >= low) & (minute[:-jump] < high)
            cells.append(f'{100 * (now[jump:] - now[:-jump])[rows].std():4.1f} in {ahead:.0f} s')
        rows = (minute >= low) & (minute < high)
        print(f'  {low:g}-{high:g} min: ' + ', '.join(cells) + f', {100 * (won - now)[rows].std():4.1f} to the end')
    print(f'\nall in {time.time() - started:.0f} s')


if __name__ == '__main__':
    main()
