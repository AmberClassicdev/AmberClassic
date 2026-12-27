#!/usr/bin/env python3
"""Checks of cycle.py with made-up games and duels:  python3 test_cycle.py"""
import argparse, os, sys, tempfile, time
import cycle

OPTIONS = argparse.Namespace(learn='decisions', pairs=30, games=10, parts=3, memory=2, since=1, most=50, edge=0.1, profile='{"base":"hard"}', lots='{"Lots":0.3}', rounds=None, one=False, start='Gen 4', next=5, free=0.0, pause=0.0, jobs=1, tool='none')


class Made(cycle.Cycle):
    """Lessons, duels and controls as written beforehand; what was asked for is noted."""

    def __init__(self, folder, lessons, duels, controls=(), rounds=1, fail=()):
        super().__init__(folder, argparse.Namespace(**{**vars(OPTIONS), 'rounds': rounds}))
        self.lessons_, self.duels, self.controls, self.did, self.fail = list(lessons), list(duels), list(controls), [], list(fail)

    def play(self, part):
        self.did.append(f'play {part}')
        if self.fail and self.fail.pop(0):
            raise RuntimeError('made to fail')
        os.makedirs(self.at(f'round-{self.state["round"]:03d}', 'games'), exist_ok=True)
        return 10 * (part + 1)

    def teach(self):
        promising = self.lessons_.pop(0)
        advice = self.at(f'advice-{self.state["round"]}')
        with open(advice, 'w') as file:
            file.write(advice)
        return {'advice': advice, 'promising': promising, 'decisions': 100, 'gain': [0.01, 0.001 if promising else -0.01, 0.02]}

    def meet(self, name, a, b, series, most):
        self.did.append(f'{name} {a}-{b}')
        return (self.duels if name == 'duel' else self.controls).pop(0), 'figures'


def check(what, good):
    print(('ok    ' if good else 'WRONG ') + what)
    return good


def main():
    good = True
    with tempfile.TemporaryDirectory() as root:
        new = lambda name, *rest, **more: Made(os.path.join(root, name), *rest, **more)
        c = new('a', [True], [cycle.BETTER]); c.run()
        good &= check('a promising advice that wins its duel becomes the best', c.state['best'] == c.at('gen-5.json') and c.did == ['play 0', 'duel new-best'])
        for word in (cycle.WORSE, cycle.UNCLEAR):
            c = new('b' + word[-3:], [True], [word]); c.run()
            good &= check(f'one that does not win ({word}) is not kept', c.state['best'] is None)
        c = new('c', [False, False, True], [cycle.BETTER]); c.run()
        good &= check('nothing promising: more games first', c.did == ['play 0', 'play 1', 'play 2', 'duel new-best'] and c.state['best'] == c.at('gen-5.json'))
        c = new('d', [False] * 3, []); c.run()
        good &= check('never promising: no duel, the best stays', c.did == ['play 0', 'play 1', 'play 2'] and c.state['best'] is None)
        c = new('e', [True, True], [cycle.BETTER, cycle.BETTER], [cycle.WORSE], rounds=2); c.run()
        good &= check('a second best that is behind the bots of the start is taken back', c.state['best'] == c.at('gen-5.json') and c.did[-1] == 'control new-start')
        c = new('f', [True], [cycle.BETTER], fail=[True, False]); c.run()
        good &= check('an error is told and the step done again', c.state['best'] == c.at('gen-5.json') and c.did == ['play 0', 'play 0', 'duel new-best'])
        c = new('g', [True], [cycle.BETTER], fail=[True] * 3)
        good &= check('three errors in a row end it, nothing changed', c.run() != 0 and c.state['best'] is None and c.state['round'] == 1)
        # Stopped after the lesson, taken up again: the games are not played again.
        c = new('h', [True], [cycle.BETTER])
        c.meet = lambda *_: (_ for _ in ()).throw(cycle.Stopped('here'))
        c.run()
        again = new('h', [], [cycle.BETTER]); again.run()
        good &= check('stopped in the duel, it goes on with the duel', again.did == ['duel new-best'] and again.state['best'] == again.at('gen-5.json'))
        c = new('l', [True] * 3, [cycle.BETTER, cycle.WORSE, cycle.BETTER], [cycle.BETTER], rounds=3); c.run(); c.tell()
        good &= check('only what is kept takes a number', [h['name'] for h in c.state['history']] == ['Gen 5', 'candidate for Gen 6', 'Gen 6'] and c.state['name'] == 'Gen 6'
                      and open(c.state['best']).read().endswith('advice-3') and open(c.at('gen-5.json')).read().endswith('advice-1'))
        c = new('m', [], []); c.state['round'] = 3
        for r in (1, 2, 3):
            os.makedirs(c.at(f'round-{r:03d}', 'games'))
        with open(c.at('bots.json'), 'w') as file:
            file.write('{"base":"easy"}')
        c.options = argparse.Namespace(**{**vars(OPTIONS), 'memory': 4, 'since': 2, 'profile': c.at('bots.json')})
        good &= check('settings out of a file, and no lesson from before a change of the bots', [f.split(os.sep)[-2] for f in c.lessons()] == ['round-002', 'round-003']
                      and '"base": "easy"' in open(c.profiles()).read())
        c = new('i', [True] * 4, [cycle.UNCLEAR] * 4, rounds=4); c.run()
        left = [r for r in range(1, 5) if os.path.isdir(c.at(f'round-{r:03d}', 'games'))]
        good &= check('games too old to learn from are cleared, the last are kept', left == [3, 4])
        c = new('k', [True, True], [cycle.UNCLEAR] * 2, rounds=None); c.options.one = True
        good &= check('one round at a time', c.run() == 0 and c.state['round'] == 2 and c.run() == 0 and c.state['round'] == 3 and c.state['history'][0]['hours'] >= 0.0)
        # The real way out: a child is run, heard, and ended by the stop file.
        c = new('j', [], [])
        good &= check('what a program says is heard', c.call([sys.executable, '-c', 'print("A is better")'], c.at('x.txt')).strip() == cycle.BETTER)
        c = new('n', [], []); c.state.update(best='C:\\bots\\loop\\gen-5.json', name='Gen 5', round=2, steps={'learned-0': {'advice': '/elsewhere/round-002/advice.json'}})
        c.save(); open(c.at('gen-5.json'), 'w').close(); c = new('n', [], [])
        good &= check('a folder brought from another system goes on', c.state['best'] == c.at('gen-5.json') and c.state['steps']['learned-0']['advice'] == c.at('round-002', 'advice.json'))
        if os.name != 'nt':
            # A game of the tool's, still running when the tool is ended.
            code = "import subprocess, sys; p = subprocess.Popen([sys.executable, '-c', 'import time; time.sleep(60)']); open(sys.argv[1], 'w').write(str(p.pid)); p.wait()"
            pid = c.at('pid')
            def stop_when_it_plays(real=c.may_go_on):
                if os.path.exists(pid): raise cycle.Stopped('here')
            c.may_go_on = stop_when_it_plays
            try:
                c.call([sys.executable, '-c', code, pid], c.at('z.txt'))
            except cycle.Stopped:
                pass
            time.sleep(0.5)
            state = f'/proc/{open(pid).read()}/stat'
            good &= check('ended, the tool leaves no game running', not os.path.exists(state) or open(state).read().split()[2] == 'Z')
        open(c.at('stop'), 'w').close()
        try:
            c.call([sys.executable, '-c', 'import time; time.sleep(60)'], c.at('y.txt'))
            good &= check('the stop file ends it', False)
        except cycle.Stopped:
            good &= check('the stop file ends it', True)
    sys.exit(0 if good else 1)


if __name__ == '__main__':
    main()
