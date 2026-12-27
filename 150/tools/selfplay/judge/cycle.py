#!/usr/bin/env python3
"""
The bots learn by playing themselves, round after round, alone:

    cycle.py run <folder> --tool <Amberline.Tools.dll> [--jobs 12] [--games 150] [--mode aram --profile <their settings>]
    cycle.py tell <folder>                              what each round cost and brought

A round (evolve.py):
    1. meet     pairs of versions about the best, all their settings a step up in one and down in the other, on draws never used before
    2. learn    what each setting is worth, from the results of all such games so far. The version believed best is this round's trial.
    3. duel     the trial against the best, on new draws, until it is proven better or has no fair chance left to be. Only one that wins becomes the best;
                won or lost, its games are lessons too, and the next round goes on from all that is known.
    4. control  a new best also meets the bots of the very start, on new draws: small gains that were luck would show here. Behind them, it is taken back.

With --learn decisions, 1 and 2 are those of before: the best bots play each other and at some decisions a lot chooses, judge.py learns from these games who is going
to win, and advise.py which decision adds to it. It found Gen 5, and in 1,198 games more nothing better.

Each version kept has the next generation's number (Gen 5, Gen 6...), its advice in gen-<number>.json and all its settings in gen-<number>-profile.json; one that has not won yet, or did not, is only a
candidate for that number. Off the Rift (--mode) they are called Version 1, Version 2..., their files the same: a generation is the Rift's. Each map has a folder of its
own, for what a setting is worth differs from one to the next.

Everything is under <folder>; a file named `stop` there ends it, and running it again goes on where it was (finished games are not played twice). It installs
nothing. The game's data come from the environment, as for the tool itself (GAME_DATA_ROOT, AMBERLINE_EXEHOST, AMBERLINE_AUTHORED_SCRIPTS).
"""
import argparse, json, os, re, shutil, signal, subprocess, sys, time
import numpy as np
import evolve

HERE = os.path.dirname(os.path.abspath(__file__))
START = {'rift': '{"base":"hard","FairEyes":true,"DodgeReaction":0.2}'}
BETTER, WORSE, UNCLEAR, NO_BETTER = 'A is better', 'A is worse', 'no clear difference', 'A is not better'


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
        # A folder is one map's: what was learned on one says nothing of another. Those from before other maps were learned are the Rift's.
        asked = getattr(options, 'mode', None)
        self.mode = self.state.get('mode') or ('rift' if os.path.exists(self.file) else asked or 'rift')
        if asked and asked != self.mode:
            sys.exit(f'{self.folder}: this folder learns {self.mode}, not {asked}')
        self.state['mode'] = self.mode

    def called(self, number):
        """What the version kept under this number is called."""
        return f'{"Gen" if self.mode == "rift" else "Version"} {number}'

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
            elif name == 'version' and 'Advice' in step:
                step['Advice'] = mine(step['Advice'], here)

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
        return name, int(name.split()[1]) + 1 if self.state['name'] else self.options.next or (5 if self.mode == 'rift' else 1)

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
        plain = self.options.profile or START.get(self.mode)
        if not plain:
            sys.exit(f'--profile is missing: the settings the bots start from on {self.mode}')
        if not plain.lstrip().startswith('{'):
            with open(plain, encoding='utf-8-sig') as file:
                plain = file.read()
        plain = json.loads(plain)
        best = {**plain, **self.state.get('profile', {}), **({'Advice': self.state['best']} if self.state['best'] else {})}
        sides = {'start': plain, 'best': best, 'learn': {**best, **json.loads(self.options.lots)}}
        if new:
            sides['new'] = {**best, 'Advice': new} if isinstance(new, str) else {**plain, **new}
        path = self.at(f'round-{self.state["round"]:03d}', 'profiles.json')
        with open(path, 'w', encoding='utf-8') as file:
            json.dump({'profiles': sides}, file, indent=1)
        return path

    def play(self, part):
        """The best bots against themselves: one game a draw, both sides drawing lots."""
        r = self.state['round']
        here = self.at(f'round-{r:03d}')
        self.call(self.tool('match', 'simulate', '--mode', self.mode, '--a', 'learn', '--b', 'learn', '--pairs', str(self.options.games), '--series', str(100000 + 100 * r + part),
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

    def meet(self, name, a, b, series, most, edge=None, proof=()):
        """A against B on new draws, until one is ruled out or `most` pairs are played (`proof`: only whether A is better). Returns the tool's word and its line of figures."""
        r = self.state['round']
        here = self.at(f'round-{r:03d}')
        said = self.call(self.tool('match', 'duel', '--mode', self.mode, '--a', a, '--b', b, '--edge', str(edge or self.options.edge), *proof, '--most', str(most), '--series', str(series + r),
                                   '--jobs', str(self.options.jobs), '--bot-tuning', self.profiles(self.state['steps'].get('version') or self.state['steps'].get('advice')), '--journal', os.path.join(here, f'{name}.jsonl')),
                         os.path.join(here, f'{name}.txt'))
        lines = [re.sub(r'^\[[\d:.]+\] ', '', line) for line in said.splitlines()]
        word = next((line for line in reversed(lines) if line in (BETTER, WORSE, UNCLEAR, NO_BETTER)), None)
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

    # ---- Learning the settings ----

    def known_settings(self):
        """The settings that are learned and where the best bots have them. They are asked of the tool once a round: another build may have more."""
        r = self.state['round']
        said = self.call(self.tool('match', 'knobs', '--mode', self.mode, '--base', 'best', '--bot-tuning', self.profiles()), self.at(f'round-{r:03d}', 'knobs.txt'))
        told = json.loads(next(line for line in reversed(said.splitlines()) if line.startswith('{')))
        # The leanings lie over the advice the best had when the settings began to be learned, and are counted from there.
        if self.state['best'] and not self.state.get('root'):
            self.state['root'] = os.path.basename(self.state['best'])
        knobs = evolve.knobs_of(told, leans=bool(self.state.get('root')), mode=self.mode)
        at = {**{k.name: told[k.name]['value'] if k.name in told else 0.0 for k in knobs}, **{n: v for n, v in self.state.get('leans', {}).items() if self.state.get('root')}}
        with open(self.at('settings.json'), 'w', encoding='utf-8') as file:
            json.dump({'knobs': [vars(k) for k in knobs], 'best': at}, file, indent=1)
        return {'knobs': [vars(k) for k in knobs], 'at': at}

    def version(self, at, best, name):
        """The settings of a version for the tool: those that differ from the best's, over them, and its advice in a file called `name`."""
        out = {**self.state.get('profile', {}), **{n: v for n, v in at.items() if not n.startswith('lean:') and v != best[n]}}
        if self.state.get('root'):
            with open(self.at(self.state['root']), encoding='utf-8') as file:
                advice = evolve.leaned(json.load(file), at)
            os.makedirs(os.path.dirname(name), exist_ok=True)
            with open(name, 'w', encoding='utf-8') as file:
                json.dump(advice, file)
            out['Advice'] = name
        return out

    def lesson(self, where, rows):
        """Puts the pairs of one series among the lessons; done again, it takes their place."""
        path = self.at('lessons.jsonl')
        rows = [row for row in evolve.read(path) if row.get('where') != where] + [{**row, 'where': where} for row in rows]
        with open(path + '.new', 'w', encoding='utf-8') as file:
            file.writelines(json.dumps(row) + '\n' for row in rows)
        os.replace(path + '.new', path)

    def gather(self, part, found):
        """Pairs of games between versions about the center, each setting a step up in one and down in the other."""
        r, knobs = self.state['round'], [evolve.Knob(**k) for k in found['knobs']]
        here, advice = self.at(f'round-{r:03d}'), self.at(f'round-{r:03d}', f'versions-{part}')
        center = {**found['at'], **{n: v for n, v in self.state.get('center', {}).items() if n in found['at']}}
        random = np.random.default_rng([r, part])
        meetings = [evolve.meeting(knobs, center, random) for _ in range(self.options.pairs)]
        with open(self.profiles(), encoding='utf-8') as file:
            start = json.load(file)['profiles']['start']
        sides = {}
        for i, (a, b) in enumerate(meetings):
            for side, at in (('a', a), ('b', b)):
                sides[f'{i}{side}'] = {**start, **self.version(at, found['at'], os.path.join(advice, f'{i}{side}.json'))}
        path, results = os.path.join(here, f'versions-{part}.json'), os.path.join(here, f'meet-{part}.jsonl')
        with open(path, 'w', encoding='utf-8') as file:
            json.dump({'profiles': sides}, file)
        self.call(self.tool('match', 'meet', '--mode', self.mode, '--meetings', str(len(meetings)), '--results', results, '--series', str(100000 + 100 * r + part), '--jobs', str(self.options.jobs),
                            '--bot-tuning', path, '--keep', os.path.join(here, 'games'), '--journal', os.path.join(here, 'games.jsonl')), os.path.join(here, f'play-{part}.txt'))
        said = {row['meeting']: row for row in evolve.read(results)}
        rows = [{'a': a, 'b': b, 'score': said[i]['score'], 'build': said[i]['build']} for i, (a, b) in enumerate(meetings) if i in said and said[i]['score'] is not None]
        if len(rows) < 0.8 * len(meetings):
            raise RuntimeError(f'{len(rows)} of {len(meetings)} pairs came to a result')
        self.lesson(f'{r}/{part}', rows)
        self.state['build'] = rows[0]['build']
        shutil.rmtree(advice, ignore_errors=True)
        return 2 * len(rows)

    def believe(self, found):
        """What all pairs so far say of the settings, and the version believed best."""
        r, knobs = self.state['round'], [evolve.Knob(**k) for k in found['knobs']]
        rows = evolve.weighed(evolve.read(self.at('lessons.jsonl')), self.state.get('build'))
        belief = evolve.Belief(knobs, found['at'], rows)
        center = {**found['at'], **{n: v for n, v in self.state.get('center', {}).items() if n in found['at']}}
        self.state['center'] = belief.next(center)
        mean, off = belief.gain(self.state['center'], found['at'])
        with open(self.at(f'round-{r:03d}', 'settings.txt'), 'w', encoding='utf-8') as file:
            file.write(f'{belief.rows} pairs, {len(knobs)} settings, a usual step worth {belief.usual:.3f}; the version believed best scores {mean:+.3f} (+-{1.96 * off:.3f}) against the best\n' + '\n'.join(belief.tell()) + '\n')
        return {'pairs': belief.rows, 'mean': mean, 'off': off, 'surest': belief.tell(3)}

    def settings_round(self):
        r, steps = self.state['round'], self.state['steps']
        found = self.step('settings', self.known_settings)
        self.state['aim'] = 2 * self.options.pairs
        games = self.step('pairs-0', lambda: self.gather(0, found))
        known = self.step('known-0', lambda: self.believe(found))
        self.say(f'round {r}: {known["pairs"]} pairs in all, {len(found["knobs"])} settings; the version believed best scores {known["mean"]:+.3f} (+-{1.96 * known["off"]:.3f}) against the best. Surest: ' + '; '.join(known['surest']))
        best, number = self.names()
        new, at, control = f'candidate for {self.called(number)}', self.state['center'], None
        steps.setdefault('version', self.version(at, found['at'], self.at(f'round-{r:03d}', 'candidate.json')))
        trial = self.trial(games, best, number)
        verdict = self.step('duel', lambda: self.meet('duel', 'new', 'best', 200000, self.options.most, self.options.trial_edge, ('--risk', str(self.options.risk), '--miss', '0.1')))
        # The duel's pairs are lessons too.
        self.lesson(f'{r}/duel', [{'a': at, 'b': found['at'], 'score': score, 'build': self.state.get('build')} for score in self.scores('duel')])
        self.say(f'round {r}: trial {trial["number"]}, {new} (A) against {best}: {verdict[0]}. {verdict[1]}')
        kept = verdict[0] == BETTER
        trial['duel'] = self.count(verdict[1])
        # The first one kept from the bots of the start has just met them.
        if kept and (self.state['name'] or self.state['best']):
            trial['state'] = 'control'
            control = self.step('control', lambda: self.meet('control', 'new', 'start', 300000, self.options.most))
            self.say(f'round {r}: {new} (A) against {self.options.start}, the start: {control[0]}. {control[1]}')
            trial['control'] = self.count(control[1])
            kept = control[0] != WORSE
        trial.update(state='won' if kept else 'lost', gen=self.called(number) if kept else None, ended=time.strftime('%Y-%m-%d %H:%M:%S'))
        if kept:
            self.state['profile'] = {n: v for n, v in steps['version'].items() if n != 'Advice'}
            self.state['leans'] = {n: v for n, v in at.items() if n.startswith('lean:')}
            if 'Advice' in steps['version']:
                self.state['best'] = self.at(f'gen-{number}.json')
                shutil.copyfile(steps['version']['Advice'], self.state['best'])
            self.state['name'] = self.called(number)
            with open(self.profiles(), encoding='utf-8') as file, open(self.at(f'gen-{number}-profile.json'), 'w', encoding='utf-8') as out:
                json.dump(json.load(file)['profiles']['best'], out, indent=1)
            self.say(f'round {r}: kept. This is {self.called(number)}, the best now')
        else:
            # From the best again, by what is believed now that the duel has spoken.
            self.state['center'] = dict(found['at'])
            self.believe(found)
            self.say(f'round {r}: trial {trial["number"]} is not kept; {best} stays the best, and its games count on')
        self.close(r, games, known['pairs'], [known['mean'], known['mean'] - 1.96 * known['off'], known['mean'] + 1.96 * known['off']], verdict[0] or None, verdict[1], control, kept, self.called(number) if kept else new, 'settings')

    def trial(self, games, best, number):
        """This round's trial among all of them (state.json, `trials`), for whoever shows how the learning goes. Taken up again, it is the same one."""
        r, trials = self.state['round'], self.state.setdefault('trials', [])
        if not trials or trials[-1]['round'] != r:
            profile = f'round-{r:03d}/trial-profile.json'
            with open(self.profiles(self.state['steps']['version']), encoding='utf-8') as file, open(self.at(profile), 'w', encoding='utf-8') as out:
                json.dump(json.load(file)['profiles']['new'], out, indent=1)
            trials.append({'number': len(trials) + 1, 'round': r, 'time': time.strftime('%Y-%m-%d %H:%M:%S'), 'games': games, 'against': best, 'for': self.called(number), 'state': 'duel', 'duel': None,
                           'control': None, 'gen': None, 'profile': profile, 'journal': f'round-{r:03d}/duel.jsonl'})
            self.save()
        return trials[-1]

    @staticmethod
    def count(figures):
        """Games won, lost and not over, off the tool's line."""
        found = re.search(r'A won (\d+), lost (\d+)(?:, not over at \d+ min (\d+))?', figures)
        return {'won': int(found[1]), 'lost': int(found[2]), 'open': int(found[3] or 0)} if found else None

    def scores(self, name):
        """The scores of a duel's pairs, off the tool's own lines (two a pair)."""
        with open(self.at(f'round-{self.state["round"]:03d}', f'{name}.txt'), encoding='utf-8', errors='replace') as file:
            games = [float(m.group(1)) for m in re.finditer(r'\] pair +\d+ A .* score ([+-]?[\d.]+)', file.read())]
        return [(a + b) / 2.0 for a, b in zip(games[::2], games[1::2])]

    def close(self, r, games, decisions, gain, duel, figures, control, kept, name, learned):
        self.state['history'].append({'round': r, 'games': games, 'decisions': decisions, 'gain': gain, 'duel': duel, 'figures': figures, 'control': control, 'kept': kept, 'name': name, 'hours': round(self.state['steps'].get('hours', 0.0), 3), 'learned': learned})
        self.state['round'], self.state['steps'] = r + 1, {}
        self.save()
        self.tidy()

    def turn(self):
        """A round begun the other way of learning is closed as it stands: its games stay where they are."""
        steps, r = self.state['steps'], self.state['round']
        if any(name.startswith('games-' if self.options.learn == 'settings' else 'pairs-') for name in steps):
            games = len(os.listdir(self.at(f'round-{r:03d}', 'games'))) if os.path.isdir(self.at(f'round-{r:03d}', 'games')) else 0
            self.say(f'round {r}: closed after {games} games, nothing kept; learning {self.options.learn} from here on')
            self.close(r, games, 0, [0.0, 0.0, 0.0], None, None, None, False, f'candidate for {self.called(self.names()[1])}', 'decisions' if self.options.learn == 'settings' else 'settings')

    def round(self):
        self.turn()
        r, steps = self.state['round'], self.state['steps']
        os.makedirs(self.at(f'round-{r:03d}'), exist_ok=True)
        if self.options.learn == 'settings':
            return self.settings_round()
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
        new = f'candidate for {self.called(number)}'
        verdict = figures = control = None
        if not found['promising']:
            self.say(f'round {r}: nothing promising in {games} games, no duel; {best} stays the best')
        else:
            steps['advice'] = found['advice']
            verdict, figures = self.step('duel', lambda: self.meet('duel', 'new', 'best', 200000, self.options.most))
            self.say(f'round {r}: {new} (A) against {best}: {verdict}. {figures}')
            kept = verdict == BETTER
            if kept and self.state['name']:
                control = self.step('control', lambda: self.meet('control', 'new', 'start', 300000, self.options.most))
                self.say(f'round {r}: {new} (A) against {self.options.start}, the start: {control[0]}. {control[1]}')
                kept = control[0] != WORSE
        if kept:
            # Under its own name, out of reach of whatever clears the rounds.
            self.state['best'], self.state['name'] = self.at(f'gen-{number}.json'), self.called(number)
            # Another advice: whatever leaned over the old one is gone.
            self.state.pop('root', None), self.state.pop('leans', None), self.state.pop('center', None)
            shutil.copyfile(steps['advice'], self.state['best'])
            self.say(f'round {r}: kept. This is {self.called(number)}, the best now')
        elif verdict:
            self.say(f'round {r}: the {new} is not kept; {best} stays the best')
        self.close(r, games, found['decisions'], found['gain'], verdict, figures, control, kept, self.called(number) if kept else new, 'decisions')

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
            what = f'{h["decisions"]} pairs in all; believed {h["gain"][0]:+.3f} of score' if h.get('learned') == 'settings' else f'{h["decisions"]} decisions; advice {100 * h["gain"][0]:+.2f} points'
            print(f'round {h["round"]}: {h["games"]} games, {h["hours"]:.1f} h; {what}; duel: {h["duel"] or "none"}; {h["name"]}{"" if h["kept"] else ", not kept"}')
        print(f'at round {self.state["round"]}; best: {self.names()[0]}')


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(required=True)
    one = commands.add_parser('run')
    one.add_argument('folder')
    one.add_argument('--tool', required=True)
    one.add_argument('--jobs', type=int, default=max(1, (os.cpu_count() or 2) - 2))
    one.add_argument('--mode', choices=sorted(evolve.ELSEWHERE), help='the map (the Rift); each has its folder and its --profile (maps.json holds what they start from), and no advice to begin with')
    one.add_argument('--learn', choices=('settings', 'decisions'), default='settings', help='what is learned: every setting at once from the results (evolve.py), or which decision is good from the judge (advise.py)')
    one.add_argument('--pairs', type=int, default=75, help='pairs of games before each trial version')
    one.add_argument('--games', type=int, default=150, help='games played before each lesson on the decisions')
    one.add_argument('--parts', type=int, default=4, help='--learn decisions: how often more games are played in one round while nothing is promising')
    one.add_argument('--folds', type=int, default=5, help='parts the draws are split in, each judged by what the others taught; fewer only for a trial of some twenty games')
    one.add_argument('--memory', type=int, default=4, help='rounds whose games are learned from')
    one.add_argument('--since', type=int, default=1, help='learn from no round before this one: the bots carry out their decisions differently since')
    one.add_argument('--most', type=int, default=200, help='pairs of games at most in a duel')
    one.add_argument('--edge', type=float, default=0.1, help='the difference of score a duel looks for (0.1: about 55 games won in 100)')
    one.add_argument('--profile', help='the bots of the start, or a file that holds their settings; on the Rift those before the rework, told only what a player knows (Gen 4 lost to them, 107 to 142)')
    one.add_argument('--trial-edge', type=float, default=0.15, help='the same for the duel of a trial version')
    one.add_argument('--risk', type=float, default=0.01, help='the odds that a trial no better than the best wins its duel')
    one.add_argument('--start', default='fair old bots', help='their name')
    one.add_argument('--next', type=int, help='the number the first version kept will have (5 on the Rift, 1 elsewhere)')
    one.add_argument('--lots', default='{"Lots":0.6}', help='what makes them draw lots')
    one.add_argument('--rounds', type=int, help='stop after this round')
    one.add_argument('--one', action='store_true', help='stop when the round at hand is done, so that loop.ps1 can play what else waits')
    one.add_argument('--free', type=float, default=15.0, help='GB to leave free on the disk')
    one.add_argument('--pause', type=float, default=30.0, help='seconds after an error')
    one.set_defaults(do=lambda args: sys.exit(Cycle(args.folder, args).run()))
    one = commands.add_parser('tell')
    one.add_argument('folder')
    one.add_argument('--start', default='fair old bots')
    one.add_argument('--next', type=int)
    one.set_defaults(do=lambda args: Cycle(args.folder, args).tell())
    args = parser.parse_args()
    args.do(args)


if __name__ == '__main__':
    main()
