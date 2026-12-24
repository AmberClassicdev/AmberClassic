#!/usr/bin/env python3
"""
Which team decision is good: learned from the bots' own games, where now and then a coin and not the rules made the choice.

    advise.py learn <folder>... --judge judge.json --out advice.json
    advise.py need <folder>... --judge judge.json          how many decisions it takes, from how much the judge's word moves

The judge says who is winning; it does not say what makes a team win: teams that go for Baron win more because those who are ahead go. So a game played to
learn from draws lots: at a new decision the team mostly does what its rules say, and sometimes stays in its lanes or takes another of its options.
Every such decision is kept with the chance each option had (`Probs`), and only what the lots changed teaches anything.

What a decision was worth: the judge's word for that team `--after` seconds later (or the result, if the match was over by then), less its word at that moment.
The advice is the part of that which an option adds to staying in the lanes, in points of the chance to win. An option's facts go in, one number comes out.
"""
import argparse, json, math, os, sys, time
import numpy as np
import judge


class Decisions:
    """All decisions open to a lot: one row each, and one row for each of their options."""

    def __init__(self, columns):
        self.columns = columns
        self.moved, self.before, self.minute, self.draw, self.situation = [], [], [], [], []
        self.won = []
        self.facts, self.of, self.chance, self.taken, self.rule = [], [], [], [], []
        self.stay_chance, self.stay_taken, self.stay_rule = [], [], []

    def done(self):
        for name, value in vars(self).items():
            if name not in ('columns', 'draw'):
                setattr(self, name, np.array(value, dtype=int if name == 'of' else float))
        self.draw = np.array(self.draw, dtype=object)
        return self


def words(game, kept, net):
    """The judge's word for each side at every row, and the numbers it was given."""
    out = {}
    for us in ('Order', 'Chaos'):
        names, x = judge.features(game, us, kept['view'], kept['games_format'] >= 2)
        if names != kept['features']:
            sys.exit('this judge was taught on other numbers than this tool makes: teach it again')
        out[us] = net.chance(x), x
    return out


def ended(game, us):
    """1: won, 0: lost; between them for a game the time limit cut."""
    return 0.5 if game.winner is None else float(game.winner == us)


def worth(game, said, us, at, after):
    """What the judge's word for `us` gained from second `at` on; a match over by then has its result, one cut by the time limit its last word."""
    time_ = game.col('time')
    now = said[us][0][max(0, int(np.searchsorted(time_, at, 'right')) - 1)]
    then = int(np.searchsorted(time_, at + after, 'left'))
    return now, (said[us][0][then] if then < len(time_) else ended(game, us) if game.winner else said[us][0][-1]) - now


def collect(games, kept, net, after, quiet=False):
    found, lots, all_rows, drawn = None, 0, 0, 0
    for game in games:
        if not game.choices or not game.choices.get('Rows'):
            continue
        # `allowed` is told after the advice of the bots that played had its say, and asked for before: not to be learned from.
        told = list(game.choices['Columns'])
        columns, use = [c for c in told if c != 'allowed'], [i for i, c in enumerate(told) if c != 'allowed']
        found = found or Decisions(columns)
        if columns != found.columns:
            sys.exit(f'{game.path}: its decisions are told in other columns than the others\'')
        said = words(game, kept, net)
        for row in game.choices['Rows']:
            all_rows += 1
            probs = row.get('Probs') or [1.0]
            # Where only one thing could happen there is nothing to compare. Where a lot could have fallen, a decision left to the rules counts as much as one drawn.
            if len(probs) < 2 or max(probs) > 1.0 - 1e-9:
                continue
            if len(probs) != len(row['Options']) + 1 or abs(sum(probs) - 1.0) > 1e-3 or probs[row['Chosen'] + 1] <= 0.0:
                sys.exit(f'{game.path}: at {row["Time"]} the chances of the options do not fit what was chosen')
            probs = [p / sum(probs) for p in probs]
            drawn += bool(row['Drawn'])
            us = row['Team']
            now, moved = worth(game, said, us, row['Time'], after)
            at = max(0, int(np.searchsorted(game.col('time'), row['Time'], 'right')) - 1)
            here = len(found.moved)
            found.moved.append(moved); found.before.append(now); found.won.append(ended(game, us) - now)
            found.minute.append(row['Time'] / 60.0); found.draw.append(game.draw)
            found.situation.append(np.append(said[us][1][at], now))
            found.stay_chance.append(probs[0]); found.stay_taken.append(row['Chosen'] == -1); found.stay_rule.append(row['Would'] == -1)
            for i, facts in enumerate(row['Options']):
                found.facts.append([float(facts[i]) for i in use]); found.of.append(here); found.chance.append(probs[i + 1])
                found.taken.append(row['Chosen'] == i); found.rule.append(row['Would'] == i)
            lots += 1
    if found is None or lots == 0:
        sys.exit('no decision of these games was open to a lot')
    if not quiet:
        print(f'{len(games)} games: {lots} decisions open to a lot ({lots / len(games):.1f} a game), {drawn} of them drawn, out of {all_rows} told; {len(set(found.draw))} draws, {len(found.facts) / lots:.1f} options each')
    return found.done()


# ---- Learning ----

class Lens:
    """The facts brought to one scale and, for `width` > 0, seen through that many fixed random bends as well: what is learned on top stays one weighted sum."""

    def __init__(self, facts, width, random):
        self.mean, self.scale = facts.mean(0), facts.std(0)
        self.scale = np.where(self.scale < 1e-3, 1.0, self.scale)
        size = facts.shape[1]
        self.turn = random.normal(0.0, 1.0 / math.sqrt(size), (size, width)) if width else None
        self.shift = random.uniform(-1.0, 1.0, width) if width else None

    def look(self, facts):
        x = np.clip((facts - self.mean) / self.scale, -5.0, 5.0)
        if self.turn is not None:
            # The weighted sum itself passes a bend as its two halves.
            x = np.hstack([np.maximum(x, 0.0), np.maximum(-x, 0.0), np.maximum(x @ self.turn + self.shift, 0.0)])
        return np.hstack([x, np.ones((len(x), 1))])

    def layers(self, weights):
        last = {'weights': weights[:-1, None].tolist(), 'bias': [float(weights[-1])], 'relu': False}
        if self.turn is None:
            return [last]
        one = np.eye(len(self.mean))
        return [{'weights': np.hstack([one, -one, self.turn]).tolist(), 'bias': [0.0] * (2 * len(one)) + self.shift.tolist(), 'relu': True}, last]


def ridge(x, y, held, free_last=True):
    """The weights that fit best while staying small: `held` as many rows' worth of doubt about each."""
    doubt = np.full(x.shape[1], float(held))
    if free_last:
        doubt[-1] = 1e-6 * len(x) + 1e-9
    return np.linalg.solve(x.T @ x + np.diag(doubt), x.T @ y)


def contrasts(d, seen):
    """
    For each decision, its taken option less what the lots would have taken on average. Staying counts zero, so only options have a part. What it is laid
    against has the situation's own part taken off, so whatever made the rules like an option cannot pass for the option's doing.
    """
    out = np.zeros((len(d.moved), seen.shape[1]))
    np.add.at(out, d.of, seen * (d.taken - d.chance)[:, None])
    return out


def expected(d, rows, y):
    """What was to be expected from the situation alone, for the decisions outside `rows`, learned on `rows`: it only takes noise away."""
    s = d.situation
    mean, scale = s[rows].mean(0), s[rows].std(0)
    x = np.hstack([np.clip((s - mean) / np.where(scale < 1e-3, 1.0, scale), -5.0, 5.0), np.ones((len(s), 1))])
    return x @ ridge(x[rows], y[rows], 100.0)


def fit(d, rows, y, width, held, seed):
    lens = Lens(d.facts[rows[d.of]], width, np.random.default_rng(seed))
    seen = lens.look(d.facts)
    return lens, seen, ridge(contrasts(d, seen)[rows], y[rows], held, free_last=False)


def doubted(d, y, width, held, seed, again=20):
    """How far off its word for an option usually is: how much it changes when other draws of the same kind had been played."""
    draws = {draw: np.flatnonzero(d.draw == draw) for draw in sorted(set(d.draw))}
    lens = Lens(d.facts, width, np.random.default_rng(seed))
    seen = lens.look(d.facts)
    x, names, random, said = contrasts(d, seen), list(draws), np.random.default_rng(seed + 1), []
    for _ in range(again):
        rows = np.concatenate([draws[names[i]] for i in random.integers(0, len(names), len(names))])
        said.append(seen @ ridge(x[rows], y[rows], held, free_last=False))
    return float(np.median(np.std(said, axis=0)[d.chance > 0.0]))


def picks(d, advantage, doubt=0.0):
    """
    The option each decision would come to with the advice, as the bots do it (TeamMind.Weighed): one worth less than staying is dropped, one the rules would not take
    has to be worth more, both by at least `doubt`, and the rules' own score
    of the others is raised by what they are worth. -1: stay. Only among options the lots could have taken. Without a `score` the best advice wins.
    """
    pull = np.clip(10.0 * advantage, -3.0, 3.0)
    score = d.facts[:, d.columns.index('score')] + pull if 'score' in d.columns else advantage
    best, index = np.full(len(d.moved), -np.inf), np.full(len(d.moved), -1)
    # Without `needed` nothing tells which the rules would take.
    theirs = d.facts[:, d.columns.index('edge')] >= d.facts[:, d.columns.index('needed')] if 'needed' in d.columns else np.ones(len(advantage), bool)
    for i in np.flatnonzero((d.chance > 0.0) & (advantage > np.where(theirs, -doubt, doubt))):
        if score[i] > best[d.of[i]]:
            best[d.of[i]], index[d.of[i]] = score[i], i
    return index


def gains(d, index, y):
    """
    For each decision, what following the advice would have brought against the rules, read off the decisions where the lots fell on one or the other, each
    counted for the rare chance it had. Honest whatever the advice is made of, as long as it did not learn from these decisions.
    """
    advised = np.where(index >= 0, d.taken[index] / np.maximum(d.chance[index], 1e-9), d.stay_taken / np.maximum(d.stay_chance, 1e-9))
    rule = np.where(d.stay_rule > 0.5, d.stay_taken / np.maximum(d.stay_chance, 1e-9), 0.0)
    np.add.at(rule, d.of, d.rule * d.taken / np.maximum(d.chance, 1e-9))
    return (advised - rule) * y


KINDS = ('turret', 'inhibitor', 'nexus', 'dragon', 'baron')


def worths(games, kept, net):
    """
    What going for each kind of thing was worth against staying, and how sure that is, by the seconds after which it is asked: a walk costs at once and what
    it was made for pays later, so that a look too early calls bad whatever is far.
    """
    lines = []
    for after in (60.0, 90.0, 120.0, 180.0, 240.0):
        d = collect(games, kept, net, after, quiet=True)
        y = d.moved - expected(d, np.ones(len(d.moved), bool), d.moved)
        line = []
        for kind in KINDS:
            if kind not in d.columns:
                continue
            went = np.zeros(len(y))
            np.add.at(went, d.of, (d.facts[:, d.columns.index(kind)] > 0.5) * (d.taken - d.chance))
            if (went > 0.0).sum() < 10:
                continue
            worth_ = went @ y / (went @ went)
            # The decisions of one draw are not many proofs but one.
            miss = {}
            for draw, one in zip(d.draw, went * (y - worth_ * went)):
                miss[draw] = miss.get(draw, 0.0) + one
            line.append(f'{kind} {100 * worth_:+.1f} (+-{196 * np.sqrt(sum(v * v for v in miss.values())) / (went @ went):.1f})')
        lines.append(f'    {after:3.0f} s: ' + ', '.join(line))
    return lines


def interval(values, draw):
    return judge.between(values, draw, np.ones(len(values)), np.random.default_rng(3), 2000)


def learn(args):
    started = time.time()
    kept, net = judge.read(args.judge)
    if kept['view'] != 'team':
        sys.exit('the judge must be one that knows what its team knows (--view team)')
    # Those cut by the time limit too: whether a game ends in time hangs on the decisions, so that leaving them out would flatter those that end games.
    games = judge.load(args.folders, kept['mode'])
    d = collect(games, kept, net, args.after)
    draws = sorted(set(d.draw))
    if len(draws) < 2 * args.folds:
        sys.exit(f'{len(draws)} draws: too few to learn from and be checked on others')
    y = {'the judge': d.moved, 'the result': d.won}
    fold = np.array([judge.fold_of(x, args.folds) for x in d.draw])

    # Each decision is judged by an advice that never saw its draw. How much to hold back is chosen on the learning part only.
    tries = [(w, h) for w in (0, 64) for h in (30.0, 300.0, 3000.0, 30000.0)]
    advantage, chosen = np.zeros(len(d.facts)), []
    left = np.zeros(len(d.moved))
    for k in range(args.folds):
        test = fold == k
        rest = ~test
        inner = fold == (k + 1) % args.folds
        lesson = rest & ~inner
        m = expected(d, lesson, d.moved)
        scores = []
        for width, held in tries:
            _, seen, w = fit(d, lesson, d.moved - m, width, held, args.seed)
            miss = (d.moved - m - contrasts(d, seen) @ w)[inner]
            scores.append(float((miss ** 2).mean()))
        width, held = tries[int(np.argmin(scores))]
        chosen.append((width, held))
        m = expected(d, rest, d.moved)
        left[test] = m[test]
        _, seen, w = fit(d, rest, d.moved - m, width, held, args.seed)
        here = test[d.of]
        advantage[here] = (seen @ w)[here]

    width, held = max(sorted(set(chosen)), key=chosen.count)
    every = np.ones(len(d.moved), bool)
    doubt = args.doubt / 100.0 if args.doubt is not None else doubted(d, d.moved - expected(d, every, d.moved), width, held, args.seed)
    index = picks(d, advantage, doubt)
    rule_index = np.full(len(d.moved), -1)
    rule_index[d.of[d.rule > 0.5]] = np.flatnonzero(d.rule > 0.5)
    print(f'\nOn draws the advice never saw, it would do otherwise than the rules {100 * np.mean(index != rule_index):.0f} % of the time')
    if 'needed' in d.columns:
        shares = lambda at: ', '.join(f'{kind} {100 * np.mean([i >= 0 and d.facts[i, d.columns.index(kind)] > 0.5 for i in at]):.0f} %' for kind in KINDS if kind in d.columns)
        print(f'    the rules go for: {shares(rule_index)}\n    the advice, taken at its word: {shares(picks(d, advantage))}\n    the advice, the rules standing where it is off by less than {100 * doubt:.2f} points: {shares(index)}')
    measured = {}
    for what, value in y.items():
        # Taking off what the situation promised changes nothing on average and makes it quieter.
        g = gains(d, index, value - (left if what == 'the judge' else 0.0))
        low, high = interval(g, d.draw)
        measured[what] = [round(float(v), 5) for v in (g.mean(), low, high)]
        print(f'    following it gains, by {what:10}: {100 * g.mean():+.2f} points of the chance to win a decision ({100 * low:+.2f} to {100 * high:+.2f})')
    low = measured['the judge'][1]
    proven = low > 0.0
    # The duel is what proves. It is worth its games once the odds are four in five that the advice is good: to be sure here would take more games than the duel.
    mean, low, high = measured['the judge']
    promising = mean > 0.84 * (high - low) / 3.92
    print('    ' + ('It is better than the rules by the judge; a duel has to confirm it.' if proven else
                    'NOT PROVEN better than the rules, but likely enough for a duel to tell.' if promising else 'NOT PROVEN better than the rules: more games, or other facts.'))

    print('\nWhat going for it was worth against staying in the lanes, in points of the chance to win, by when the judge is asked again:')
    print('\n'.join(worths(games, kept, net)))

    # The one that is kept learns from all of them, with what the parts chose most often.
    m = expected(d, every, d.moved)
    lens, seen, w = fit(d, every, d.moved - m, width, held, args.seed)
    if width == 0:
        order = np.argsort(-np.abs(w[:-1]))
        print('\nWhat it goes by, most first (points for one usual step of the fact): ' + ', '.join(f'{d.columns[i]} {100 * w[i]:+.1f}' for i in order[:12]))
    kept_file = {
        'kind': 'amberline team advice', 'version': 1, 'mode': kept['mode'], 'fair_in_a_match': True, 'proven': proven, 'promising': promising, 'decisions': len(d.moved), 'draws': len(draws),
        'after': args.after, 'features': d.columns, 'mean': lens.mean.tolist(), 'scale': lens.scale.tolist(), 'clip': 5.0, 'doubt': round(doubt, 5), 'layers': lens.layers(w),
        'out': 'points of the chance to win over staying in the lanes (0.01 = one point)', 'measured_on_unseen_draws': measured,
    }
    with open(args.out, 'w', encoding='utf-8') as file:
        json.dump(kept_file, file)
    print(f'\n{args.out}: {"a weighted sum" if width == 0 else f"{width} bends"}, {os.path.getsize(args.out) / 1024:.0f} KB, all in {time.time() - started:.0f} s')


def advice_of(kept, facts):
    """What a file of advice says of these options: what the C# side must find too."""
    x = np.clip((np.asarray(facts, float) - np.array(kept['mean'])) / np.array(kept['scale']), -kept['clip'], kept['clip'])
    for layer in kept['layers']:
        x = x @ np.array(layer['weights']) + np.array(layer['bias'])
        if layer['relu']:
            x = np.maximum(x, 0.0)
    return x[:, 0]


def need(args):
    """How many decisions show a gain: from how far the judge's word moves in ordinary games, with no lot drawn."""
    kept, net = judge.read(args.judge)
    games = [g for g in judge.load(args.folders, kept['mode']) if g.winner is not None]
    moved = {after: [] for after in (30.0, 60.0, 90.0, 120.0, 1e9)}
    for game in games:
        said = words(game, kept, net)
        for at in np.arange(14 * 60.0, game.col('time')[-1], 60.0):
            for after in moved:
                moved[after].append(worth(game, said, 'Order', at, after)[1])
    print(f'{len(games)} games, {len(moved[60.0])} moments after 14 minutes, one a minute')
    print('How far the word moves, and the decisions by lot (one in five stays where the rules would go) that show an average gain, 95 % sure, 4 times in 5:')
    for after, values in moved.items():
        sd = float(np.std(values))
        count = lambda gain: (1.96 + 0.84) ** 2 * sd ** 2 / (0.8 * 0.2 * gain ** 2)
        print(f'    {"to the end " if after > 1e8 else f"{after:3.0f} s later"}: {100 * sd:4.1f} points; {count(0.01):8.0f} decisions for a gain of 1 point, {count(0.02):7.0f} for 2, {count(0.05):6.0f} for 5')


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(required=True)
    for name, run in (('learn', learn), ('need', need)):
        one = commands.add_parser(name)
        one.add_argument('folders', nargs='+')
        one.add_argument('--judge', required=True)
        if name == 'learn':
            one.add_argument('--out', required=True)
            one.add_argument('--after', type=float, default=150.0, help='seconds after a decision at which its worth is read: half a minute more than a lot is held at most')
            one.add_argument('--doubt', type=float, help='points the advice must be worth to go against the rules (default: how much it changes with other draws)')
            one.add_argument('--folds', type=int, default=5)
            one.add_argument('--seed', type=int, default=1)
        one.set_defaults(run=run)
    args = parser.parse_args()
    args.run(args)


if __name__ == '__main__':
    main()
