#!/usr/bin/env python3
"""
The bots learn by playing themselves, round after round, alone:

    cycle.py run <folder> --tool <Amberline.Tools.dll> [--jobs 12] [--games 150]
    cycle.py tell <folder>                              what each round cost and brought

A round:
    1. play     the best bots play each other on draws never used before; at some decisions a lot chooses (see advise.py)
    2. judge    judge.py learns from these games who is going to win
    3. learn    advise.py learns which decision adds to the chance to win, and checks itself on draws it has not seen. Not better there: more games.
    4. duel     bots with the new advice against the best, on new draws, until one is ruled out. Only a new version that wins becomes the best.
    5. control  a new best also meets the bots of the very start, on new draws: small gains that were luck would show here. Behind them, it is taken back.

Each version kept has the next generation's number (Gen 5, Gen 6...) and its advice in gen-<number>.json; one that has not won yet, or did not, is only a
candidate for that number.

Everything is under <folder>; a file named `stop` there ends it, and running it again goes on where it was (finished games are not played twice). It installs
nothing. The game's data come from the environment, as for the tool itself (GAME_DATA_ROOT, AMBERLINE_EXEHOST, AMBERLINE_AUTHORED_SCRIPTS).
"""
import argparse, json, os, re, shutil, signal, subprocess, sys, time

HERE = os.path.dirname(os.path.abspath(__file__))
BETTER, WORSE, UNCLEAR = 'A is better', 'A is worse', 'no clear difference'


class Stopped(Exception):
    pass


class Cycle:
    def __init__(self, folder, options):
        self.folder, self.options = os.path.abspath(folder), options
        os.makedirs(self.folder, exist_ok=True)
        self.file, self.clock = self.at('state.json'), time.time()
        # The rounds done, the round at hand with its steps so far, and the best advice (None: the bots as they were given).
        self.state = {'best': None, 'name': None, 'round': 1, 'steps': {}, 'history': []}
        if os.path.exists(self.file):
            with open(self.file, encoding='utf-8') as file:
                self.state = json.load(file)
            self.move_in()

    def at(self, *names):
        return os.path.join(self.folder, *names)

    def move_in(self):
        """A folder brought from elsewhere, also from another system: the files its state names are the ones it holds."""
        def mine(path, *under):
            return path if os.path.exists(path) else self.at(*under, re.split(r'[\\/]', path)[-1])
        if self.state['best']:
            self.state['best'] = mine(self.state['best'])
            if not os.path.exists(self.state['best']):
                sys.exit(f'{self.state["best"]}: the best version is not there')
        here = f'round-{self.state["round"]:03d}'
        steps = self.state['steps']
        for name, step in steps.items():
            if name == 'advice':
                steps[name] = mine(step, here)
            elif isinstance(step, dict) and 'advice' in step:
                step['advice'] = mine(step['advice'], here)

    def save(self):
        # Written beside and put in place at once: a cut in the middle leaves the old one.
        with open(self.file + '.new', 'w', encoding='utf-8') as file:
            json.dump(self.state, file, indent=1)
        os.replace(self.file + '.new', self.file)

    def beat(self):
        """The time spent on the round, told as it goes: a loop that is killed must not forget it."""
        now, steps = time.time(), self.state['steps']
        steps['hours'] = steps.get('hours', 0.0) + (now - self.clock) / 3600.0
        self.clock = now
        self.save()

    def say(self, line):
        line = f'{time.strftime("%Y-%m-%d %H:%M:%S")} {line}'
        print(line, flush=True)
        with open(self.at('log.txt'), 'a', encoding='utf-8') as file:
            file.write(line + '\n')

    def names(self):
        """The best bots' name, and the number a new version would get."""
        name = self.state['name'] or self.options.start
        return name, int(name.split()[1]) + 1 if self.state['name'] else self.options.next

    # ---- The outside: the tool and the two learners ----

    def call(self, words, out):
        """Runs a program below normal priority, its words kept in `out`; ended by the stop file."""
        flags = {'creationflags': subprocess.BELOW_NORMAL_PRIORITY_CLASS} if os.name == 'nt' else {'preexec_fn': lambda: os.nice(10), 'start_new_session': True}
        with open(out, 'w', encoding='utf-8') as file:
            child = subprocess.Popen(words, stdout=file, stderr=subprocess.STDOUT, **flags)
            try:
                while True:
                    try:
                        code = child.wait(5)
                        break
                    except subprocess.TimeoutExpired:
                        self.may_go_on()
                        if time.time() - self.clock > 60.0:
                            self.beat()
            except BaseException:
                self.end(child)
                raise
        with open(out, encoding='utf-8', errors='replace') as file:
            said = file.read()
        if code != 0:
            raise RuntimeError(f'{os.path.basename(out)}: ended with {code}: ' + ' / '.join(said.strip().splitlines()[-3:]))
        return said

    @staticmethod
    def end(child):
        """The child and the games it started."""
        if child.poll() is not None:
            return
        if os.name == 'nt':
            subprocess.run(['taskkill', '/T', '/F', '/PID', str(child.pid)], capture_output=True)
        else:
            # Ended alone, the tool would leave its games running.
            os.killpg(child.pid, signal.SIGTERM)
            try:
                child.wait(10)
            except subprocess.TimeoutExpired:
                pass
            try:
                os.killpg(child.pid, signal.SIGKILL)
            except ProcessLookupError:
                pass
        child.wait(30)

    def may_go_on(self):
        if os.path.exists(self.at('stop')):
            raise Stopped('a stop file is there')
        free = shutil.disk_usage(self.folder).free / 2 ** 30
        if free < self.options.free:
            raise Stopped(f'{free:.0f} GB free on the disk, less than {self.options.free:g}')

    def tool(self, *words):
        tool = self.options.tool
        return ['dotnet', tool, *words] if tool.endswith('.dll') else [tool, *words]

    def profiles(self, new=None):
        """The settings the sides of this round play with."""
        plain = self.options.profile
        if not plain.lstrip().startswith('{'):
            with open(plain, encoding='utf-8-sig') as file:
                plain = file.read()
        plain = json.loads(plain)
        best = {**plain, **({'Advice': self.state['best']} if self.state['best'] else {})}
        sides = {'start': plain, 'best': best, 'learn': {**best, **json.loads(self.options.lots)}}
        if new:
            sides['new'] = {**plain, 'Advice': new}
        path = self.at(f'round-{self.state["round"]:03d}', 'profiles.json')
        with open(path, 'w', encoding='utf-8') as file:
            json.dump({'profiles': sides}, file, indent=1)
        return path

    def play(self, part):
        """The best bots against themselves: one game a draw, both sides drawing lots."""
        r = self.state['round']
        here = self.at(f'round-{r:03d}')
        self.call(self.tool('match', 'simulate', '--mode', 'rift', '--a', 'learn', '--b', 'learn', '--pairs', str(self.options.games), '--series', str(100000 + 100 * r + part),
                            '--jobs', str(self.options.jobs), '--bot-tuning', self.profiles(), '--keep', os.path.join(here, 'games'), '--journal', os.path.join(here, 'games.jsonl')),
                  os.path.join(here, f'play-{part}.txt'))
        return len(os.listdir(os.path.join(here, 'games')))

    def lessons(self):
        """The folders learned from: this round's and the few before it."""
        r = self.state['round']
        folders = [self.at(f'round-{i:03d}', 'games') for i in range(max(1, self.options.since, r - self.options.memory + 1), r + 1)]
        return [f for f in folders if os.path.isdir(f)]

    def teach(self):
        here = self.at(f'round-{self.state["round"]:03d}')
        judge, advice, folds = os.path.join(here, 'judge.json'), os.path.join(here, 'advice.json'), str(self.options.folds)
        # Without hidden layers: on the 142 draws of the first round that was better on games not seen (by 0.004 to 0.017 of log loss).
        self.call([sys.executable, os.path.join(HERE, 'judge.py'), 'train', *self.lessons(), '--format', '2', '--hidden', '', '--folds', folds, '--out', judge], os.path.join(here, 'judge.txt'))
        self.call([sys.executable, os.path.join(HERE, 'advise.py'), 'learn', *self.lessons(), '--judge', judge, '--folds', folds, '--out', advice], os.path.join(here, 'advice.txt'))
        with open(advice, encoding='utf-8') as file:
            learned = json.load(file)
        return {'advice': advice, 'promising': learned['promising'], 'decisions': learned['decisions'], 'gain': learned['measured_on_unseen_draws']['the judge']}

    def meet(self, name, a, b, series, most):
        """A against B on new draws, until one is ruled out or `most` pairs are played. Returns the tool's word and its line of figures."""
        r = self.state['round']
        here = self.at(f'round-{r:03d}')
        said = self.call(self.tool('match', 'duel', '--mode', 'rift', '--a', a, '--b', b, '--edge', str(self.options.edge), '--most', str(most), '--series', str(series + r),
                                   '--jobs', str(self.options.jobs), '--bot-tuning', self.profiles(self.state['steps'].get('advice')), '--journal', os.path.join(here, f'{name}.jsonl')),
                         os.path.join(here, f'{name}.txt'))
        lines = [re.sub(r'^\[[\d:.]+\] ', '', line) for line in said.splitlines()]
        word = next((line for line in reversed(lines) if line in (BETTER, WORSE, UNCLEAR)), None)
        if word is None:
            raise RuntimeError(f'{name}: the tool gave no verdict')
        return word, next((line for line in lines if ' pairs: A won ' in line), '')

    # ---- The round ----

    def step(self, name, do):
        """Does a step once, however often the round is taken up again."""
        steps = self.state['steps']
        if name not in steps:
            self.may_go_on()
            self.clock = time.time()
            steps[name] = do()
            self.beat()
        return steps[name]

    def round(self):
        r, steps = self.state['round'], self.state['steps']
        os.makedirs(self.at(f'round-{r:03d}'), exist_ok=True)
        part = 0
        while True:
            games = self.step(f'games-{part}', lambda: self.play(part))
            found = self.step(f'learned-{part}', self.teach)
            low, high = 100 * found['gain'][1], 100 * found['gain'][2]
            self.say(f'round {r}: {games} games, {found["decisions"]} decisions open to a lot; on draws never seen the new advice gains {100 * found["gain"][0]:+.2f} points a decision ({low:+.2f} to {high:+.2f})')
            if found['promising'] or part + 1 >= self.options.parts:
                break
            part += 1
        kept, (best, number) = False, self.names()
        new = f'candidate for Gen {number}'
        verdict = figures = control = None
        if not found['promising']:
            self.say(f'round {r}: nothing promising in {games} games, no duel; {best} stays the best')
        else:
            steps['advice'] = found['advice']
            verdict, figures = self.step('duel', lambda: self.meet('duel', 'new', 'best', 200000, self.options.most))
            self.say(f'round {r}: {new} (A) against {best}: {verdict}. {figures}')
            kept = verdict == BETTER
            if kept and self.state['best']:
                control = self.step('control', lambda: self.meet('control', 'new', 'start', 300000, self.options.most))
                self.say(f'round {r}: {new} (A) against {self.options.start}, the start: {control[0]}. {control[1]}')
                kept = control[0] != WORSE
        if kept:
            # Under its own name, out of reach of whatever clears the rounds.
            self.state['best'], self.state['name'] = self.at(f'gen-{number}.json'), f'Gen {number}'
            shutil.copyfile(steps['advice'], self.state['best'])
            self.say(f'round {r}: kept. This is Gen {number}, the best now')
        elif verdict:
            self.say(f'round {r}: the {new} is not kept; {best} stays the best')
        self.state['history'].append({'round': r, 'games': games, 'decisions': found['decisions'], 'gain': found['gain'], 'duel': verdict, 'figures': figures, 'control': control, 'kept': kept, 'name': f'Gen {number}' if kept else new, 'hours': round(steps['hours'], 3)})
        self.state['round'], self.state['steps'] = r + 1, {}
        self.save()
        self.tidy()

    def tidy(self):
        """The games too old to learn from again go; what was learned and said from them stays."""
        old = self.state['round'] - self.options.memory - 1
        if old >= 1:
            shutil.rmtree(self.at(f'round-{old:03d}', 'games'), ignore_errors=True)

    def run(self):
        failed, last = 0, self.state['round'] if self.options.one else self.options.rounds
        # Asked to end, or its window closed: as with Ctrl+C, no game is left running.
        for name in ('SIGTERM', 'SIGHUP'):
            if hasattr(signal, name):
                signal.signal(getattr(signal, name), signal.default_int_handler)
        self.say(f'start: round {self.state["round"]}, the best is {self.names()[0]}')
        try:
            while last is None or self.state['round'] <= last:
                try:
                    self.round()
                    failed = 0
                except (RuntimeError, OSError, ValueError) as error:
                    failed += 1
                    self.say(f'ERROR {failed}: {error}')
                    if failed >= 3:
                        raise Stopped('three errors in a row')
                    time.sleep(self.options.pause)
            self.say('stop: the rounds asked for are done')
            return 0
        except Stopped as why:
            self.say(f'stop: {why}')
        except KeyboardInterrupt:
            self.say('stop: interrupted')
        # Whoever started it must not take this for the work done and start it again at once.
        return 3

    def tell(self):
        for h in self.state['history']:
            print(f'round {h["round"]}: {h["games"]} games, {h["decisions"]} decisions, {h["hours"]:.1f} h; advice {100 * h["gain"][0]:+.2f} points; duel: {h["duel"] or "none"}; {h["name"]}{"" if h["kept"] else ", not kept"}')
        print(f'at round {self.state["round"]}; best: {self.names()[0]}')


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(required=True)
    one = commands.add_parser('run')
    one.add_argument('folder')
    one.add_argument('--tool', required=True)
    one.add_argument('--jobs', type=int, default=max(1, (os.cpu_count() or 2) - 2))
    one.add_argument('--games', type=int, default=150, help='games played before each lesson')
    one.add_argument('--parts', type=int, default=4, help='how often more games are played in one round while nothing is promising')
    one.add_argument('--folds', type=int, default=5, help='parts the draws are split in, each judged by what the others taught; fewer only for a trial of some twenty games')
    one.add_argument('--memory', type=int, default=4, help='rounds whose games are learned from')
    one.add_argument('--since', type=int, default=1, help='learn from no round before this one: the bots carry out their decisions differently since')
    one.add_argument('--most', type=int, default=400, help='pairs of games at most in a duel')
    one.add_argument('--edge', type=float, default=0.1, help='the difference of score a duel looks for (0.1: about 55 games won in 100)')
    one.add_argument('--profile', default='{"base":"hard","FairEyes":true,"DodgeReaction":0.2}', help='the bots of the start, or a file that holds their settings: those before the rework, told only what a player knows (Gen 4 lost to them, 107 to 142)')
    one.add_argument('--start', default='fair old bots', help='their name')
    one.add_argument('--next', type=int, default=5, help='the number the first version kept will have')
    one.add_argument('--lots', default='{"Lots":0.6}', help='what makes them draw lots')
    one.add_argument('--rounds', type=int, help='stop after this round')
    one.add_argument('--one', action='store_true', help='stop when the round at hand is done, so that loop.ps1 can play what else waits')
    one.add_argument('--free', type=float, default=15.0, help='GB to leave free on the disk')
    one.add_argument('--pause', type=float, default=30.0, help='seconds after an error')
    one.set_defaults(do=lambda args: sys.exit(Cycle(args.folder, args).run()))
    one = commands.add_parser('tell')
    one.add_argument('folder')
    one.add_argument('--start', default='fair old bots')
    one.add_argument('--next', type=int, default=5)
    one.set_defaults(do=lambda args: Cycle(args.folder, args).tell())
    args = parser.parse_args()
    args.do(args)


if __name__ == '__main__':
    main()
