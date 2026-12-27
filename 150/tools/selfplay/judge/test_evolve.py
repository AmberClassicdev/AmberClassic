#!/usr/bin/env python3
"""Checks of evolve.py and of the rounds that use it, on made-up settings and a made-up tool: no match is played.   python3 test_evolve.py"""
import argparse, json, os, re, stat, sys, tempfile
import numpy as np
import advise, cycle, evolve

# A tool whose bots are as strong as its settings say: fights at 1.7 and trips home at 0.55 are best, Dragon should be left alone, the rest changes nothing.
TOOL = '''#!%s
import json, sys, random
sys.path.insert(0, %r)
import advise
a = sys.argv[2:]
g = dict(zip(a[1::2], a[2::2]))
KNOBS = {'FightOdds': [0.8, 2.0], 'HomeHealth': [0.2, 0.6], 'SallyLead': [1.0, 7.0], 'TeamEngage': [0.0, 1.2], 'TeamKeep': [-0.8, 0.4], 'TeamLeave': [-1.5, 0.0], 'TeamStay': [-0.8, 0.4], 'AbyssKeep': [-1.2, 0.4]}
HARD = {'FightOdds': 1.35, 'HomeHealth': 0.4, 'SallyLead': 7.0, 'TeamEngage': 0.3, 'TeamKeep': -0.05, 'TeamLeave': -0.3, 'TeamStay': -0.1, 'AbyssKeep': -0.5}
P = json.load(open(g['--bot-tuning']))['profiles']
def strength(p):
    p = {**HARD, **p}
    out = -1.5 * (p['FightOdds'] - 1.7) ** 2 - 8.0 * (p['HomeHealth'] - 0.55) ** 2
    if 'Advice' in p:
        advice = json.load(open(p['Advice']))
        fact = lambda i: [1.0 if j == i else 0.0 for j in range(len(advice['features']))]
        out -= 20.0 * float(advise.advice_of(advice, [fact(advice['features'].index('dragon'))])[0] - advise.advice_of(advice, [fact(-1)])[0])
    return out
def pair(x, y, i):
    r = random.Random(repr((g.get('--series'), a[0], i)))
    return max(-1.0, min(1.0, strength(P[x]) - strength(P[y]) + r.gauss(0.0, 0.3)))
if a[0] == 'knobs':
    print(json.dumps({k: {'min': v[0], 'max': v[1], 'value': {**HARD, **P[g['--base']]}[k]} for k, v in KNOBS.items()}))
elif a[0] == 'meet':
    with open(g['--results'], 'w') as out:
        for i in range(int(g['--meetings'])):
            out.write(json.dumps({'meeting': i, 'build': 'X', 'score': round(pair(f'{i}a', f'{i}b', i), 4)}) + '\\n')
elif a[0] == 'duel':
    said = [pair(g['--a'], g['--b'], i) for i in range(60)]
    for i, s in enumerate(said):
        for side in ('Order', 'Chaos'):
            print(f'[00:00:01] pair {i + 1:3} A {side} WON   30.0 min  kills 1-1 structures 1-1 gold 1.0k-1.0k  score {s:+.2f}')
    mean = sum(said) / len(said)
    print(f'[00:00:02] 60 pairs: A won 70, lost 40, not over at 45 min 10; 30.0 min on average when over; mean score {mean:+.2f}')
    print('[00:00:02] ' + ('A is better' if mean > 0.05 else 'A is not better' if '--risk' in g else 'A is worse' if mean < -0.05 else 'no clear difference'))
'''


def check(what, good):
    print(('ok    ' if good else 'WRONG ') + what)
    return bool(good)


def advice():
    """An advice of the shape advise.py makes, with nine bends."""
    random = np.random.default_rng(4)
    names = ['minute', 'dragon', 'baron', 'arrive']
    lens = advise.Lens(random.normal(0.0, 1.0, (50, 4)), 9, random)
    return {'features': names, 'mean': [0.0] * 4, 'scale': [1.0] * 4, 'clip': 5.0, 'layers': lens.layers(random.normal(0.0, 0.01, 18))}


def main():
    good, random = True, np.random.default_rng(1)

    # What the pairs say is what is true, and as sure as it claims to be.
    inside, right = [], []
    for run in range(12):
        made = evolve.Made(30, 0.4, np.random.default_rng(run))
        rows = []
        for _ in range(300):
            a, b = evolve.meeting(made.knobs, made.start, made.random)
            rows.append({'a': a, 'b': b, 'score': made.pair(a, b)})
        belief = evolve.Belief(made.knobs, made.start, rows)
        true = made.bend * made.best
        off = np.sqrt(np.diag(belief.cover)[:30])
        inside.append(np.mean(np.abs(belief.mean[:30] - true) < 1.96 * off)); right.append(np.corrcoef(belief.mean[:30], true)[0, 1])
    good &= check(f'the worth of a setting is inside its interval {100 * np.mean(inside):.0f} % of the time, and goes with the truth (r {np.mean(right):.2f})', np.mean(inside) > 0.88 and np.mean(right) > 0.7)

    # Bots that stand at the best place already, with settings that all cost when they are moved: nothing worse may be kept.
    kept = worse = 0
    for run in range(20):
        made = evolve.Made(30, 0.4, np.random.default_rng(100 + run))
        made.start = {k.name: float(round(v, 5)) for k, v in zip(made.knobs, made.best)}
        _, _, k, w = evolve.climb(made, 600)
        kept, worse = kept + k, worse + w
    good &= check(f'from the best place nothing is kept but by a rare chance ({kept} times in 20 runs of 1,200 games, {worse} of them worse)', kept <= 2)
    made = [evolve.Made(60, 0.6, np.random.default_rng(200 + run)) for run in range(10)]
    ends = [evolve.climb(m, 1000)[0][-1][1] for m in made]
    good &= check(f'it climbs: {np.mean(ends):+.2f} of the 0.60 there is, in 2,000 games', np.mean(ends) > 0.2 and min(ends) >= 0.0)

    # The leanings are laid over the advice exactly.
    old = advice()
    new = evolve.leaned(old, {'lean:dragon': 0.004, 'lean:bold': -0.002, 'lean:hidden': 0.004, 'FightOdds': 1.5})
    x = random.normal(0.0, 2.0, (200, 4))
    want = advise.advice_of(old, x) + 0.004 * np.clip(x[:, 1], -5.0, 5.0) - 0.002
    good &= check('a leaning adds its fact to the word of the advice and nothing else', np.allclose(advise.advice_of(new, x), want, atol=1e-12) and old == advice())

    # Mirrored versions: opposite steps about the center, inside the ranges, sound.
    told = {'TeamEngage': {'min': 0.0, 'max': 1.2, 'value': 0.3}, 'TeamKeep': {'min': -0.8, 'max': 0.4, 'value': -0.05}, 'TeamLeave': {'min': -1.5, 'max': 0.0, 'value': -0.3}, 'TeamStay': {'min': -0.8, 'max': 0.4, 'value': -0.1},
            'SallyLead': {'min': 1.0, 'max': 7.0, 'value': 7.0}, 'PointHold': {'min': 0.0, 'max': 20.0, 'value': 5.0}}
    knobs = evolve.knobs_of(told, leans=False)
    center = {n: k['value'] for n, k in told.items()}
    pairs = [evolve.meeting(knobs, center, random) for _ in range(200)]
    good &= check('every version stands inside the ranges and makes sense, and other maps\' settings are left out',
                  'PointHold' not in pairs[0][0] and all(evolve.sound(v) and all(k.least - 1e-9 <= v[k.name] <= k.most + 1e-9 for k in knobs) for p in pairs for v in p))
    good &= check('one that is off at its end is tried on against off', {round(p[0]['SallyLead'], 3) for p in pairs} == {3.0, 7.0})
    good &= check('both ways of each setting are as frequent', all(80 < sum(p[0][k.name] > p[1][k.name] for p in pairs) < 120 for k in knobs if not k.name.startswith('Team')))
    # Each map learns what does something there; how an advice counts, only where there is one.
    named = lambda mode, leans=False: {k.name for k in evolve.knobs_of({n: {'min': 0.0, 'max': 1.0, 'value': 0.5} for n in
        ('FightOdds', 'TeamKeep', 'TeamJoin', 'AbyssKeep', 'AltarWalk', 'SiegeHold', 'PointHold', 'PressWalk', 'PressKeep', 'BaronEven', 'BaronAheadWorth', 'DragonEdge', 'GuardOdds', 'HomeGold', 'AimPatience', 'AdviceWeight')}, leans, mode)}
    good &= check('each map learns its own settings', named('rift') == {'FightOdds', 'TeamKeep', 'TeamJoin', 'PressWalk', 'PressKeep', 'BaronEven', 'BaronAheadWorth', 'DragonEdge', 'GuardOdds', 'HomeGold', 'AdviceWeight'}
                  and named('treeline') == {'FightOdds', 'TeamKeep', 'TeamJoin', 'AltarWalk', 'SiegeHold', 'PressWalk', 'BaronEven', 'HomeGold'}
                  and named('oldtreeline') == {'FightOdds', 'TeamKeep', 'TeamJoin', 'SiegeHold', 'PressWalk', 'PressKeep', 'DragonEdge', 'HomeGold'}
                  and named('aram') == {'FightOdds', 'AbyssKeep', 'PressWalk'} and named('dominion') == {'FightOdds', 'TeamKeep', 'TeamJoin', 'PointHold', 'HomeGold'} and 'AdviceWeight' in named('treeline', True))
    # The Proving Grounds' own line holds too.
    abyss = [evolve.Knob('AbyssEngage', -0.5, 1.2, 0.425), evolve.Knob('AbyssKeep', -1.2, 0.4, 0.4), evolve.Knob('AbyssLeave', -2.5, -0.2, 0.575)]
    middle = {'AbyssEngage': 0.2, 'AbyssKeep': -0.5, 'AbyssLeave': -1.2}
    met = [evolve.meeting(abyss, middle, random) for _ in range(100)]
    lower = evolve.Belief(abyss, middle, [{'a': a, 'b': b, 'score': float(np.sign(b['AbyssEngage'] - a['AbyssEngage']) + np.sign(a['AbyssKeep'] - b['AbyssKeep'])) * 0.4} for a, b in met]).next(middle)
    good &= check('and in the Proving Grounds a team that goes in stays in', all(v['AbyssEngage'] >= v['AbyssKeep'] + 0.05 and v['AbyssKeep'] >= v['AbyssLeave'] for v in [lower, *(v for p in met for v in p)]))
    belief = evolve.Belief(knobs, center, [{'a': a, 'b': b, 'score': float(np.sign(b['TeamEngage'] - a['TeamEngage'])) * 0.5} for a, b in pairs])
    good &= check('the version believed best makes sense too', evolve.sound(belief.next(center)))

    if os.name != 'nt':
        with tempfile.TemporaryDirectory() as root:
            tool = os.path.join(root, 'tool')
            with open(tool, 'w') as file:
                file.write(TOOL % (sys.executable, os.path.dirname(os.path.abspath(__file__))))
            os.chmod(tool, os.stat(tool).st_mode | stat.S_IXUSR)
            loop = os.path.join(root, 'loop')
            options = argparse.Namespace(learn='settings', pairs=75, games=10, parts=4, memory=2, since=1, most=50, edge=0.1, trial_edge=0.15, risk=0.01, profile='{"base":"hard"}', lots='{}', rounds=4, one=False, start='fair old bots', next=5, free=0.0,
                                         pause=0.0, jobs=1, tool=tool, folds=5)
            # Taken up from a round of the other way of learning, as on the machine that plays.
            os.makedirs(os.path.join(loop, 'round-003', 'games'))
            with open(os.path.join(loop, 'gen-5.json'), 'w') as file:
                json.dump(advice(), file)
            with open(os.path.join(loop, 'state.json'), 'w') as file:
                json.dump({'best': 'gen-5.json', 'name': 'Gen 5', 'round': 3, 'steps': {'games-0': 150, 'hours': 1.0}, 'history': []}, file)
            c = cycle.Cycle(loop, options)
            c.options.rounds = 6
            code = c.run()
            s = c.state
            good &= check('a round begun the old way is closed and the new way begins', code == 0 and s['history'][0]['learned'] == 'decisions' and s['history'][1]['learned'] == 'settings' and s['round'] == 7)
            good &= check(f'it finds what these bots lack ({s["name"]}: ' + ', '.join(f'{n} {v:g}' for n, v in sorted(s.get('profile', {}).items()) if n in ('FightOdds', 'HomeHealth')) + ')',
                          s['name'] != 'Gen 5' and 1.45 < s['profile']['FightOdds'] <= 2.0 and 0.44 < s['profile']['HomeHealth'] <= 0.6 and s['leans']['lean:dragon'] < 0.0)
            with open(c.at(s['name'].lower().replace(' ', '-') + '-profile.json')) as file:
                whole = json.load(file)
            good &= check('what is kept can be played again from its own files', whole['base'] == 'hard' and whole['FightOdds'] == s['profile']['FightOdds'] and whole['Advice'] == s['best'] and os.path.exists(s['best']))
            trials = s['trials']
            good &= check('every round has its trial, told with how it ended', [t['round'] for t in trials] == [4, 5, 6] and all(t['state'] in ('won', 'lost') and t['games'] == 150 and t['duel'] == {'won': 70, 'lost': 40, 'open': 10} for t in trials)
                          and [t['gen'] for t in trials if t['state'] == 'won'] == [h['name'] for h in s['history'] if h['kept']] and all(json.load(open(c.at(t['profile'])))['base'] == 'hard' for t in trials))
            rows = evolve.read(c.at('lessons.jsonl'))
            good &= check('the pairs of the duels are lessons too, each series once', any(r['where'].endswith('duel') for r in rows) and max(sum(r['where'] == w for r in rows) for w in {r['where'] for r in rows}) <= 75)
            c.say = lambda line: None
            c.tell()
            # Stopped after the games and moved elsewhere, it goes on without playing them again.
            os.rename(loop, loop + '2')
            again = cycle.Cycle(loop + '2', options)
            again.options.rounds = 7
            again.options.parts = 1
            good &= check('its folder can move', again.run() == 0 and again.state['best'].startswith(loop + '2'))
            # Another map: from nothing, without an advice.
            there = cycle.Cycle(os.path.join(root, 'points'), argparse.Namespace(**{**vars(options), 'mode': 'dominion', 'rounds': 3, 'next': None}))
            code, s = there.run(), there.state
            won = [t for t in s['trials'] if t['state'] == 'won']
            good &= check(f'another map learns without an advice ({s["name"]}: {s.get("profile")})', code == 0 and s['mode'] == 'dominion' and s['best'] is None and won and s['name'] == won[-1]['gen'] == f'Version {len(won)}'
                          and s['profile']['FightOdds'] > 1.45 and 'HomeHealth' not in s['profile'] and won[0]['control'] is None and all(t['control'] for t in won[1:]) and s['trials'][0]['for'] == 'Version 1')
            with open(there.at(f'gen-{len(won)}-profile.json')) as file:
                whole = json.load(file)
            good &= check('what it keeps is all in its file of settings', 'Advice' not in whole and whole == {'base': 'hard', **s['profile']} and not os.path.exists(there.at('gen-1.json')))
            again = cycle.Cycle(there.folder, argparse.Namespace(**{**vars(options), 'mode': None}))
            try:
                cycle.Cycle(there.folder, argparse.Namespace(**{**vars(options), 'mode': 'aram'}))
                mixed = True
            except SystemExit:
                mixed = False
            good &= check('a folder stays with its map', again.mode == 'dominion' and not mixed)
    print('all good' if good else 'SOMETHING IS WRONG')
    sys.exit(0 if good else 1)


if __name__ == '__main__':
    main()
