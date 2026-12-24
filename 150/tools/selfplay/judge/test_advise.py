#!/usr/bin/env python3
"""
Checks of advise.py on made-up decisions whose true worth is known:  python3 test_advise.py
1. Teams that are ahead are made to go for the boss, which is worth nothing: the advice must not call it good (it is what a plain average does).
2. What an option is truly worth, by its facts, is found again, and the gain read off the lots is the true one.
3. Where nothing is to be learned, nothing is called proven, but for the one time in forty that chance allows.
4. The file says the same as the advice it was made from.
"""
import json, sys
import numpy as np
import advise

COLUMNS = ['boss', 'health', 'men', 'minute']


def made_up(count, true, random, noise=0.12, draws=150):
    d = advise.Decisions(COLUMNS)
    gain = 0.0
    for i in range(count):
        ahead, minute = random.normal(), random.uniform(14, 35)
        options = [[1.0, random.uniform(0, 1), random.integers(2, 6), minute], [0.0, random.uniform(0, 1), random.integers(2, 6), minute]]
        # The rules: the boss when ahead, else the turret, or nothing when behind.
        rule = 0 if ahead > 0.4 else 1 if ahead > -0.4 else -1
        probs = np.array([0.15, 0.075, 0.075])
        probs[rule + 1] += 0.7
        chosen = random.choice(3, p=probs) - 1
        worths = [true(o) for o in options]
        d.moved.append(0.10 * ahead + (worths[chosen] if chosen >= 0 else 0.0) + random.normal(0.0, noise))
        d.before.append(0.5); d.won.append(d.moved[-1] + random.normal(0.0, 0.3)); d.minute.append(minute); d.draw.append(f'rift/{i * draws // count}')
        d.situation.append([ahead + random.normal(0.0, 0.5), minute])
        d.stay_chance.append(probs[0]); d.stay_taken.append(chosen == -1); d.stay_rule.append(rule == -1)
        for k, o in enumerate(options):
            d.facts.append(o); d.of.append(i); d.chance.append(probs[k + 1]); d.taken.append(chosen == k); d.rule.append(rule == k)
        gain += max(0.0, *worths) - (worths[rule] if rule >= 0 else 0.0)
    return d.done(), gain / count


def taught(d, width=0, held=300.0):
    half = np.array([hash_ % 2 == 0 for hash_ in (int(x.split('/')[1]) for x in d.draw)])
    m = advise.expected(d, half, d.moved)
    lens, seen, w = advise.fit(d, half, d.moved - m, width, held, 1)
    return half, m, lens, seen, w


def check(what, good, said):
    print(('ok    ' if good else 'WRONG ') + what + ': ' + said)
    return good


def main():
    random, good = np.random.default_rng(5), True

    d, _ = made_up(20000, lambda o: 0.0, random)
    _, _, _, seen, w = taught(d)
    went = d.taken * (d.facts[:, 0] == 1.0) > 0.5
    plain = d.moved[d.of[went]].mean() - d.moved[d.stay_taken > 0.5].mean()
    boss = (seen @ w)[d.facts[:, 0] == 1.0].mean()
    good &= check('a boss worth nothing, taken by those ahead', abs(boss) < 0.01 < plain, f'advice {100 * boss:+.1f} points, a plain average would say {100 * plain:+.1f}')

    true = lambda o: (0.05 if o[0] else 0.02) - 0.08 * o[1] + 0.01 * (o[2] - 3)
    d, best = made_up(20000, true, random)
    for width in (0, 64):
        half, m, lens, seen, w = taught(d, width, 100.0)
        advantage, truth = seen @ w, np.array([true(o) for o in d.facts])
        off = np.sqrt(((advantage - truth)[~half[d.of]] ** 2).mean())
        g = advise.gains(d, advise.picks(d, advantage, 0.0), d.moved - m)[~half]
        low, high = advise.interval(g, d.draw[~half])
        good &= check(f'what options are worth, {width} bends', off < 0.02 and low < best < high and low > 0.0,
                      f'off by {100 * off:.1f} points; gain read off the lots {100 * g.mean():+.1f} ({100 * low:+.1f} to {100 * high:+.1f}), the best possible is {100 * best:+.1f}')
        kept = {'mean': lens.mean.tolist(), 'scale': lens.scale.tolist(), 'clip': 5.0, 'layers': lens.layers(w)}
        same = advise.advice_of(json.loads(json.dumps(kept)), d.facts[:500])
        good &= check(f'the file, {width} bends', np.abs(same - advantage[:500]).max() < 1e-9, 'says the same')

    wrong = 0
    for i in range(40):
        d, _ = made_up(1500, lambda o: 0.0, random)
        half, m, _, seen, w = taught(d)
        low, _ = advise.interval(advise.gains(d, advise.picks(d, seen @ w, 0.0), d.moved - m)[~half], d.draw[~half])
        wrong += low > 0.0
    good &= check('nothing to learn', wrong <= 4, f'called better {wrong} times in 40')
    sys.exit(0 if good else 1)


if __name__ == '__main__':
    main()
