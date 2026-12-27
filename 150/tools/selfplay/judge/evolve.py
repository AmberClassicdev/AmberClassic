#!/usr/bin/env python3
"""
What the bots' settings should be: learned from the results of games in which all of them vary at once.

    evolve.py tell <folder>              what is known of each setting so far
    evolve.py plan [--settings 97]       how many games it takes, on made-up settings whose truth is known

advise.py learns one thing, what the team goes for after the lane phase, and reads what a choice was worth off the judge. Both have come to their end (27
December 2026): in 1,198 games nothing better than Gen 5 was found, and the judge's word disagreed with the result of the match. Here:
  - every setting self-play may change (`match knobs`) is learned: fights, trades, retreats, trips home, sieges, bosses, waves, and how the team weighs its choices;
  - version A has each setting a step up or down, drawn by lot, and version B the opposite, so that one pair of games says something about every setting;
  - only the result of the match counts, over all its length.

A pair's score is taken for a weighted sum: what each setting's step is worth, less what being far from its best place costs. How large such worths usually are is
itself learned from the games (`Belief`), so that few games move the settings little and nothing is read into noise. The duel is still what proves (cycle.py).
"""
import argparse, json, math, os, sys
import numpy as np

# Settings that do nothing for these bots on Summoner's Rift: other maps' own, those of a team that holds one aim (HoldsAim, off), one champion's.
ELSEWHERE = ('Abyss', 'Altar', 'Siege', 'Point', 'Aim', 'Rage')
# A step, as a share of a setting's range. One that is off at its end takes a step long enough to be on (SallyLead: 3 against 7).
STEP, STEPS = 0.2, {'SallyLead': 1.0 / 3.0}
# How the team weighs its options, laid over what was learned of them (advise.py): points of the chance to win for one usual step of a fact. At this size
# one of them alone changes one choice in twenty, and all together two in five (measured on the choices kept in 1,198 games).
LEANS = ('bold', 'inhibitor', 'dragon', 'baron', 'middle', 'arrive', 'waveCount', 'covered', 'part', 'answer', 'hidden')
LEAN, LEAN_MOST = 0.004, 0.02


class Knob:
    """One number that is learned: where it may go, and how long a step is."""

    def __init__(self, name, least, most, step):
        self.name, self.least, self.most, self.step = name, least, most, step

    def inside(self, value):
        return min(self.most, max(self.least, value))


def knobs_of(told, leans=True):
    """From what `match knobs` tells: the settings of the Rift, and the leanings."""
    out = [Knob(name, k['min'], k['max'], STEPS.get(name, STEP) * (k['max'] - k['min'])) for name, k in told.items() if not name.startswith(ELSEWHERE)]
    return out + ([Knob('lean:' + name, -LEAN_MOST, LEAN_MOST, LEAN) for name in LEANS] if leans else [])


def sound(at):
    """Whether the numbers make sense together (Knob.Sound of the tool): a team that would go in, stay and leave at once has no line to hold."""
    engage, keep, leave, stay = (at.get(name) for name in ('TeamEngage', 'TeamKeep', 'TeamLeave', 'TeamStay'))
    if None in (engage, keep, leave, stay):
        return True
    return engage >= keep + 0.05 and stay >= leave + 0.05 and keep >= leave and engage > stay


def meeting(knobs, center, random):
    """Two versions about `center`, each setting a step up in one and down in the other. Near the end of a range both stand inside it."""
    for tries in range(500):
        a, b = {}, {}
        for k, way in zip(knobs, random.integers(0, 2, len(knobs)) * 2 - 1):
            middle = min(k.most - k.step, max(k.least + k.step, center[k.name]))
            a[k.name], b[k.name] = round(middle + way * k.step, 5), round(middle - way * k.step, 5)
        if sound(a) and sound(b):
            return a, b
    raise RuntimeError('no two sound versions about these settings')


# ---- What was learned laid over the advice ----

def leaned(advice, at):
    """The file of advice with the leanings of `at` laid over it: exactly the old word plus each leaning times its fact as the network sees it."""
    out = json.loads(json.dumps(advice))
    first, last = out['layers'][0], out['layers'][-1]
    width = len(out['features'])
    for name, value in at.items():
        if not name.startswith('lean:') or value == 0.0:
            continue
        name = name[5:]
        if name == 'bold':
            last['bias'][0] += value
            continue
        if name not in out['features']:
            continue
        i = out['features'].index(name)
        if len(out['layers']) == 1:
            last['weights'][i][0] += value
        else:
            # The first layer passes each fact as its two halves (advise.Lens).
            if len(out['layers']) != 2 or first['weights'][i][i] != 1.0 or first['weights'][i][width + i] != -1.0:
                raise ValueError('this advice has another shape than those of advise.py')
            last['weights'][i][0] += value
            last['weights'][width + i][0] -= value
    return out


# ---- What the games say ----

class Belief:
    """
    What each setting is worth, from pairs of games. In steps x away from `origin`, a version's strength is sum(slope * x - bend * x * x / 2), and a pair's score
    the difference of two strengths and noise. Before any game a slope is 0 give or take `usual`, and a bend such that a usual slope is used up some `REACH` steps
    away; `usual` is the size under which the scores seen were the likeliest.
    """
    REACH = 2.5

    def __init__(self, knobs, origin, rows):
        self.knobs, self.origin = knobs, origin
        n = len(knobs)
        a, b = (np.array([[self.steps(k, row[side]) for k in knobs] for row in rows]).reshape(len(rows), n) for side in ('a', 'b'))
        y = np.array([row['score'] for row in rows], float)
        x = np.hstack([a - b, -(a * a - b * b) / 2.0])
        weight = np.array([row.get('weight', 1.0) for row in rows], float)
        # All that is needed of the games, however many there are.
        xx, xy, yy, many = x.T @ (x * weight[:, None]), x.T @ (weight * y), float(weight @ (y * y)), len(y)
        whole = 0.21 if many < 20 else float(np.clip(yy / weight.sum(), 0.05, 0.6))
        moved = float((x[:, :n] ** 2).sum(1).mean()) if many else 0.0
        best = None
        for usual in np.geomspace(0.002, 0.08, 17):
            before = np.concatenate([np.zeros(n), np.full(n, usual / self.REACH)])
            spread = np.concatenate([np.full(n, usual ** 2), np.full(n, (usual / self.REACH) ** 2)])
            # The noise is what the settings' own part leaves of the scores' spread.
            noise = max(0.05, whole - usual ** 2 * moved)
            inverse = xx / noise + np.diag(1.0 / spread)
            low = np.linalg.cholesky(inverse)
            pull = (xy - xx @ before) / noise
            part = np.linalg.solve(low, pull)
            left = (yy - 2.0 * before @ xy + before @ xx @ before) / noise
            # How likely the scores are under this size. One a few times larger or smaller than 0.012 has to earn it.
            likely = -0.5 * (many * math.log(noise) + np.log(spread).sum() + left - part @ part) - np.log(np.diag(low)).sum() - 0.5 * math.log(usual / 0.012) ** 2
            if best is None or likely > best[0]:
                best = likely, usual, noise, before + np.linalg.solve(low.T, part), inverse
        _, self.usual, self.noise, self.mean, inverse = best
        self.cover = np.linalg.inv(inverse)
        self.n, self.rows = n, len(y)

    def steps(self, knob, at):
        # A setting that was not there when the game was played stood where it stands without being set.
        return (at.get(knob.name, self.origin[knob.name]) - self.origin[knob.name]) / knob.step

    def gain(self, a, b):
        """What `a` scores against `b`: the mean of what is believed, and how far off it may be."""
        x, z = (np.array([self.steps(k, at) for k in self.knobs]) for at in (a, b))
        x = np.concatenate([x - z, -(x * x - z * z) / 2.0])
        return float(x @ self.mean), float(math.sqrt(max(0.0, x @ self.cover @ x)))

    def worth(self, i):
        """One step of setting i from the origin."""
        return float(self.mean[i]), float(math.sqrt(self.cover[i, i]))

    def next(self, center, far=1.5):
        """The settings believed best, no more than `far` steps from `center`, each moved only as far as its worth is known: the unsure stay about where they are."""
        out = {}
        for i, k in enumerate(self.knobs):
            slope, bend = self.mean[i], max(self.mean[self.n + i], 0.5 * self.usual / self.REACH)
            sure = slope * slope / (slope * slope + self.cover[i, i])
            here = self.steps(k, center)
            to = here + float(np.clip(sure * slope / bend - here, -far, far))
            out[k.name] = round(k.inside(self.origin[k.name] + to * k.step), 5)
        # Bent back toward the center until the team's lines agree with one another.
        share = 1.0
        while not sound(out) and share > 1e-3:
            share *= 0.7
            for name in ('TeamEngage', 'TeamKeep', 'TeamLeave', 'TeamStay'):
                out[name] = round(center[name] + share * (out[name] - center[name]), 5)
        if not sound(out):
            for name in ('TeamEngage', 'TeamKeep', 'TeamLeave', 'TeamStay'):
                out[name] = center[name]
        return out

    def tell(self, most=None):
        """The settings by how sure their worth is, best known first."""
        order = sorted(range(self.n), key=lambda i: -abs(self.worth(i)[0]) / self.worth(i)[1])
        return [f'{self.knobs[i].name} {self.origin[self.knobs[i].name]:g}: a step of {self.knobs[i].step:g} is worth {self.worth(i)[0]:+.3f} +- {1.96 * self.worth(i)[1]:.3f}' for i in order[:most]]


# ---- The rows ----

def read(path):
    """The lessons kept so far; the last line of one that was cut off may be half written."""
    rows = []
    if os.path.exists(path):
        with open(path, encoding='utf-8') as file:
            for line in file:
                try:
                    rows.append(json.loads(line))
                except ValueError:
                    pass
    return rows


def weighed(rows, build):
    """Games of another build of the bots or of their server count half: most of what they showed still holds."""
    return [{**row, 'weight': 1.0 if row.get('build') == build else 0.5} for row in rows if row.get('score') is not None]


# ---- On made-up settings ----

class Made:
    """Settings whose worth is known: each has a best place some steps away, and a pair of games is a pair of draws about the difference of two strengths."""

    def __init__(self, n, total, random, away=2.0):
        self.knobs = [Knob(f'k{i}', -12.0, 12.0, 1.0) for i in range(n)]
        self.start = {k.name: 0.0 for k in self.knobs}
        self.best = np.clip(random.normal(0.0, away, n), -3.0 * away, 3.0 * away)
        # Few settings matter much and most little.
        size = random.exponential(1.0, n) ** 1.5
        self.bend = size * total / max(1e-9, float((size * self.best ** 2 / 2.0).sum()))
        self.random = random

    def strength(self, at):
        x = np.array([at[k.name] for k in self.knobs])
        return float((self.bend * (self.best * x - x * x / 2.0)).sum())

    def pair(self, a, b, spread=0.46):
        # The score of a pair is as spread as the real ones (0.39 to 0.52), and cannot pass the ends of the scale.
        return float(np.clip(math.tanh(self.strength(a) - self.strength(b)) + self.random.normal(0.0, spread), -1.0, 1.0))


def duel(draw, edge, most, least=12, risk=0.05):
    """The tool's own sequential test (SelfPlayStatistics.Judge): +1 better, -1 worse, 0 open, and the pairs it took."""
    said, line = [], math.log((1.0 - risk) / risk)
    for _ in range(most):
        said.append(draw())
        if len(said) >= least:
            v = max(0.05 ** 2, float(np.var(said, ddof=1)))
            m = float(np.mean(said))
            if len(said) * edge * (m - edge / 2.0) / v >= line:
                return 1, said
            if len(said) * edge * (-m - edge / 2.0) / v >= line:
                return -1, said
    return 0, said


def climb(made, pairs, batch=50, far=1.5, edge=0.1, most=200, wanted=0.08, sure=0.9):
    """The loop of cycle.py on made-up settings: (pairs played, true strength of the best) at each step, the versions kept, and those kept that were worse."""
    best, center = dict(made.start), dict(made.start)
    rows, played, path, kept, wrong, since = [], 0, [(0, 0.0)], 0, 0, 0
    while played < pairs:
        for _ in range(batch):
            a, b = meeting(made.knobs, center, made.random)
            rows.append({'a': a, 'b': b, 'score': made.pair(a, b)})
        played += batch
        since += 1
        belief = Belief(made.knobs, best, rows)
        center = belief.next(center, far)
        mean, off = belief.gain(center, best)
        if promising(mean, off, wanted, sure):
            word, said = duel(lambda: made.pair(center, best), edge, most)
            played += len(said)
            rows += [{'a': center, 'b': best, 'score': s} for s in said]
            if word > 0:
                kept, wrong = kept + 1, wrong + (made.strength(center) < made.strength(best))
                best = dict(center)
            else:
                center = Belief(made.knobs, best, rows).next(best, far)
        path.append((played, made.strength(best)))
    return path, kept, wrong


def promising(mean, off, wanted=0.08, sure=0.9):
    """Worth its duel: believed to score that much, and nine times in ten more than nothing."""
    return mean >= wanted and mean >= 1.2816 * off if sure == 0.9 else mean >= wanted and mean >= 1.645 * off


def plan(args):
    for total in args.total:
        ends, kepts, wrongs = [], 0, 0
        marks = [int(g) for g in args.games]
        for run in range(args.runs):
            made = Made(args.settings, total, np.random.default_rng(1000 + run))
            path, kept, wrong = climb(made, marks[-1] // 2)
            ends.append([[s for p, s in path if 2 * p <= m][-1] for m in marks])
            kepts, wrongs = kepts + kept, wrongs + wrong
        ends = np.array(ends)
        print(f'{args.settings} settings, {total:+.2f} of score to be had in all; {args.runs} runs, {kepts / args.runs:.1f} versions kept a run, {100 * wrongs / max(1, kepts):.0f} % of them wrongly')
        for m, column in zip(marks, ends.T):
            print(f'    after {m:5d} games: {column.mean():+.3f} on average, {np.percentile(column, 10):+.3f} to {np.percentile(column, 90):+.3f} in eight runs of ten; some gain in {100 * (column > 0.02).mean():.0f} %')


def tell(args):
    with open(os.path.join(args.folder, 'settings.json'), encoding='utf-8') as file:
        state = json.load(file)
    knobs = [Knob(**k) for k in state['knobs']]
    rows = read(os.path.join(args.folder, 'lessons.jsonl'))
    rows = weighed(rows, rows[-1]['build'] if rows else None)
    belief = Belief(knobs, state['best'], rows)
    print(f'{len(rows)} pairs, {len(knobs)} settings; a usual step is worth {belief.usual:.3f}')
    print('\n'.join('    ' + line for line in belief.tell()))


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(required=True)
    one = commands.add_parser('tell')
    one.add_argument('folder')
    one.set_defaults(run=tell)
    one = commands.add_parser('plan')
    one.add_argument('--settings', type=int, default=97)
    one.add_argument('--total', type=float, nargs='+', default=[0.0, 0.2, 0.5, 1.0], help='what the best place of all of them together would score against the start')
    one.add_argument('--games', type=int, nargs='+', default=[500, 1000, 2000, 4000])
    one.add_argument('--runs', type=int, default=20)
    one.set_defaults(run=plan)
    args = parser.parse_args()
    args.run(args)


if __name__ == '__main__':
    main()
