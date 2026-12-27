#!/usr/bin/env python3
"""
Bots against bots on a Linux computer (made for Bazzite, also a server without a screen): plays the series of file.txt one after another, then learns
round after round, one map after another. The words on screen are French: they are for the owner.

    fenetre.sh                the window (app/), which calls the commands below
    robots.sh                 the same in a terminal
    robots.sh start | stop    in the background; stopping keeps the finished games, starting goes on where it was
    robots.sh status          what is being played and the scores
    robots.sh jobs <n>        games at once (0: chosen from the machine)
    robots.sh send            one zip with the results and the kept games
    robots.sh check           whether the package works here

Everything is in this folder: nothing is installed in the system. file.txt holds one series a line: name | words | 'sans fin'. Those
'sans fin' come after all others and take turns: the one whose last turn ended first is next. Words that start with
'simulate' or 'duel' go to Amberline.Tools match; 'python' runs one of the package's own programs, which must go on where it was when started again. {dossier},
{outil} and {jobs} stand for this folder, the tool and the games at once.
"""
import ctypes, fcntl, gzip, json, math, os, re, select, shlex, shutil, signal, subprocess, sys, time, zipfile, zlib

HERE = os.path.dirname(os.path.abspath(__file__))
UNIT = 'parties-robots'
SERIES = {
    'gen5-contre-gen1': ('Gen 5', 'Gen 1 (robots en ligne)'),
    'baron-ordre': ('Dragon et Baron corrigés', 'les mêmes sans la correction'),
    'prudent-contre-gen5': ('Candidat à la Gen 6 (prudent)', 'Gen 5'),
    'tt-nouveaux-contre-en-ligne': ('TT, nouveaux robots', 'les robots en ligne'),
    'aram-nouveaux-contre-en-ligne': ('ARAM, nouveaux robots', 'les robots en ligne'),
    'dominion-nouveaux-contre-en-ligne': ('Dominion, nouveaux robots', 'les robots en ligne'),
    'ancienne-tt-nouveaux-contre-en-ligne': ('Ancienne TT, nouveaux robots', 'les robots en ligne'),
}
# What each map learned is kept apart: folder, the line of file.txt that plays it, the map.
LEARNING = [('boucle', 'apprentissage', 'Faille'), ('boucle-tt', 'apprentissage-tt', 'TT'), ('boucle-aram', 'apprentissage-aram', 'ARAM'), ('boucle-dominion', 'apprentissage-dominion', 'Dominion')]


def at(*names):
    return os.path.join(HERE, *names)


TOOL, LOG, STOP, LOCK = at('outil', 'Amberline.Tools'), at('resultats', 'journal.txt'), at('stop'), at('verrou')


def read(path, otherwise=''):
    try:
        with open(path, encoding='utf-8', errors='replace') as file:
            return file.read()
    except FileNotFoundError:
        return otherwise


def write(path, text):
    """Beside, then in place at once: a power cut leaves the old one or the new one."""
    with open(path + '.tmp', 'w', encoding='utf-8') as file:
        file.write(text)
        file.flush()
        os.fsync(file.fileno())
    os.replace(path + '.tmp', path)


def settings():
    return {'jobs': 0, 'max_go': 20, 'libre_min_go': 10, **json.loads(read(at('reglages.json'), '{}'))}


def memory():
    values = {line.split(':')[0]: int(line.split()[1]) for line in read('/proc/meminfo').splitlines()}
    return values['MemTotal'] / 2 ** 20


def jobs():
    """A game takes under 1 GB; 4 GB and a quarter of the threads (2 at least) are left to the system."""
    threads, asked = len(os.sched_getaffinity(0)), int(settings()['jobs'])
    return min(threads, asked) if asked > 0 else max(1, min(threads - max(2, threads // 4), int(memory() - 4)))


def running():
    with open(LOCK, 'a') as file:
        try:
            fcntl.flock(file, fcntl.LOCK_SH | fcntl.LOCK_NB)
            return False
        except BlockingIOError:
            return True


def queue():
    lines = [line.strip() for line in read(at('file.txt')).splitlines()]
    parts = [[p.strip() for p in line.split('|')] for line in lines if line and not line.startswith('#')]
    return [(p[0], p[1], len(p) > 2 and p[2] == 'sans fin') for p in parts if len(p) > 1]


def longest_ago(names):
    """Of the endless lines, the one whose last turn ended first. One that was interrupted has not ended its turn, and goes on."""
    ended = {m[1]: i for i, m in enumerate(re.finditer(r'^\S+ \S+ fini (\S+)$', read(LOG), re.M))}
    return min(names, key=lambda name: ended.get(name, -1))


def result(name, kind):
    return at('resultats', f'{name}.{kind}')


# ---- The scores ----

def games(name):
    """The finished games of a series: seed and what A made of it (1 won, 0 lost, a half: not over)."""
    found = []
    for line in read(result(name, 'jsonl')).splitlines():
        try:
            row = json.loads(line)
            if row['game']['Outcome'] != 'crash':
                found.append((row['seed'], {True: 1.0, False: 0.0, None: 0.5}[row['game']['AWon']]))
        except (ValueError, KeyError, TypeError):
            pass    # the last line of a run that was cut off
    return found


def student(freedom):
    """The two-sided 95 % point of Student's law."""
    small = [12.706, 4.303, 3.182, 2.776]
    if freedom <= len(small):
        return small[max(1, freedom) - 1]
    z, n = 1.959964, freedom
    return z + (z ** 3 + z) / (4 * n) + (5 * z ** 5 + 16 * z ** 3 + 3 * z) / (96 * n * n)


def share(found):
    """A's share of the wins and its margin. The unit is the pair: the same draw with the sides swapped."""
    draws = {}
    for seed, won in found:
        draws.setdefault(seed, []).append(won)
    pairs = [sum(p) / 2 for p in draws.values() if len(p) == 2]
    if len(pairs) < 12:
        return None
    mean = sum(pairs) / len(pairs)
    spread = max(0.15 ** 2, sum((p - mean) ** 2 for p in pairs) / (len(pairs) - 1))
    return mean, student(len(pairs) - 1) * math.sqrt(spread / len(pairs))


def score(name):
    found = games(name)
    a, b = SERIES.get(name, ('la première version', "l'autre"))
    words = f'{sum(w == 1 for _, w in found)} gagnées, {sum(w == 0 for _, w in found)} perdues, {sum(w == 0.5 for _, w in found)} sans vainqueur'
    known = share(found)
    if known is None:
        return f'{words}. Trop tôt pour conclure.'
    mean, margin = known
    verdict = f'{a} : plus forts.' if mean - margin > 0.5 else f'{a} : plus faibles.' if mean + margin < 0.5 else 'Pas de différence prouvée.'
    return f'{words} ({100 * mean:.0f} %, marge ± {100 * margin:.0f}). {verdict}'


def choose():
    """The settings the learning plays with: the Dragon and Baron correction stays unless the series proved it weaker."""
    known = share(games('baron-ordre'))
    if known is None:
        sys.exit("la série baron-ordre n'a pas assez de parties")
    weaker = known[0] + known[1] < 0.5
    write(at('boucle', 'bots-choisis.json'), read(at('reglages', 'bots-sans-reglages-boss.json' if weaker else 'bots.json')))
    print('Apprentissage ' + ('SANS' if weaker else 'avec') + ' la correction Dragon et Baron. ' + score('baron-ordre'))


# ---- The loop ----

class Stopped(Exception):
    pass


def descendants():
    """Every process this one started, however far down."""
    children = {}
    for pid in filter(str.isdigit, os.listdir('/proc')):
        try:
            with open(f'/proc/{pid}/stat') as file:
                children.setdefault(int(file.read().rsplit(')', 1)[1].split()[1]), []).append(int(pid))
        except (FileNotFoundError, ProcessLookupError):
            pass
    found, left = [], [os.getpid()]
    while left:
        new = children.get(left.pop(), [])
        found += new
        left += new
    return found


class Loop:
    def __init__(self):
        self.jobs, self.sized, self.size, self.awake = jobs(), 0.0, 0.0, []
        self.limits = settings()

    def say(self, line):
        line = f'{time.strftime("%Y-%m-%d %H:%M:%S")} {line}'
        print(line, flush=True)
        with open(LOG, 'a', encoding='utf-8') as file:
            file.write(line + '\n')

    def may_go_on(self):
        if os.path.exists(STOP):
            raise Stopped('demandé')
        if time.time() - self.sized < 60:
            return
        self.sized, total = time.time(), 0
        for folder, _, names in os.walk(HERE):
            for name in names:
                try:
                    total += os.lstat(os.path.join(folder, name)).st_size
                except FileNotFoundError:
                    pass
        free = shutil.disk_usage(HERE).free / 2 ** 30
        if total / 2 ** 30 > self.limits['max_go']:
            raise Stopped(f'le dossier occupe {total / 2 ** 30:.0f} Go, plus que la limite de {self.limits["max_go"]} Go')
        if free < self.limits['libre_min_go']:
            raise Stopped(f'il reste {free:.0f} Go libres sur le disque, moins que le minimum de {self.limits["libre_min_go"]} Go')

    def stay_awake(self):
        """Asks each system that knows how not to go to sleep; the asking ends with this process, however it ends."""
        until = ['tail', f'--pid={os.getpid()}', '-f', '/dev/null']
        ways = [['systemd-inhibit', '--what=idle:sleep', '--who=Parties de robots', '--why=Parties en cours', *until],
                ['kde-inhibit', '--power', *until], ['gnome-session-inhibit', '--inhibit', 'suspend:idle', *until]]
        for words in ways:
            if shutil.which(words[0]):
                self.awake.append((words[0], subprocess.Popen(words, stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)))
        time.sleep(2)
        held = [name for name, child in self.awake if child.poll() is None]
        self.say('mise en veille bloquée par ' + ', '.join(held) if held else "ATTENTION la mise en veille n'est pas bloquée")

    def repair(self):
        """A power cut may leave a file half written: a kept game that cannot be read goes, the learning's state comes back from its copy."""
        loops = [folder for folder, _, _ in LEARNING if os.path.isdir(at(folder))]
        folders = [at('parties')] + [at(loop, name, 'games') for loop in loops for name in sorted(os.listdir(at(loop))) if name.startswith('round-')]
        for folder in filter(os.path.isdir, folders):
            for name in os.listdir(folder):
                path = os.path.join(folder, name)
                try:
                    # To its end: the sum kept there tells a whole file from a cut one.
                    with gzip.open(path) as file:
                        while file.read(1 << 20):
                            pass
                    if not os.path.getsize(path):
                        raise EOFError
                except (OSError, EOFError, zlib.error):
                    os.remove(path)
                    self.say(f'partie illisible retirée : {name}')
        for state in [at(loop, 'state.json') for loop in loops]:
            if not os.path.exists(state) and not os.path.exists(state + '.copie'):
                continue
            try:
                json.loads(read(state))
                shutil.copyfile(state, state + '.copie')
            except ValueError:
                if os.path.exists(state + '.copie'):
                    write(state, read(state + '.copie'))
                    self.say("état de l'apprentissage repris de sa copie")
                else:
                    # Cut in its very first round: nothing is lost by beginning it again.
                    os.remove(state)
                    self.say("état de l'apprentissage illisible, il recommence")

    def end(self, child):
        """The program and every game it started. The learning program is given the time to end its own."""
        if child.poll() is None:
            child.terminate()
            try:
                child.wait(45)
            except subprocess.TimeoutExpired:
                pass
        keep = {c.pid for _, c in self.awake}
        for pid in descendants():
            if pid not in keep:
                try:
                    os.kill(pid, signal.SIGKILL)
                except ProcessLookupError:
                    pass
        child.wait(30)

    def play(self, name, words):
        words = [w.replace('{dossier}', HERE).replace('{outil}', TOOL).replace('{jobs}', str(self.jobs)) for w in shlex.split(words)]
        if words[0] == 'python':
            words = [sys.executable, *words[1:]]
        else:
            words = [TOOL, 'match', *words, '--jobs', str(self.jobs), '--journal', result(name, 'jsonl')]
        temp = at('tmp')
        shutil.rmtree(temp, ignore_errors=True)
        os.makedirs(temp)
        environment = {
            **os.environ, 'TMPDIR': temp, 'PYTHONDONTWRITEBYTECODE': '1', 'PYTHONNOUSERSITE': '1',
            'GAME_DATA_ROOT': at('jeu', 'projects', 'lol_game_client', 'releases', '0.0.0.51'), 'AMBERLINE_EXEHOST': at('exehost', 'exehost'), 'AMBERLINE_AUTHORED_SCRIPTS': at('scripts'),
            # The same numbers and the same rules whatever the system's language and libraries.
            'DOTNET_SYSTEM_GLOBALIZATION_INVARIANT': '1', 'DOTNET_CLI_TELEMETRY_OPTOUT': '1',
        }
        self.say(f'début {name}')
        with open(result(name, 'txt'), 'a', encoding='utf-8') as out, open(result(name, 'erreurs.txt'), 'w', encoding='utf-8') as errors:
            child = subprocess.Popen(words, cwd=temp, env=environment, stdin=subprocess.DEVNULL, stdout=out, stderr=errors)
            try:
                while True:
                    try:
                        return child.wait(3)
                    except subprocess.TimeoutExpired:
                        self.may_go_on()
            finally:
                self.end(child)
                shutil.rmtree(temp, ignore_errors=True)

    def run(self):
        failed = {}
        self.say(f'départ, {self.jobs} parties en même temps')
        try:
            self.stay_awake()
            self.repair()
            while True:
                self.may_go_on()
                left = [(n, w, e) for n, w, e in queue() if not os.path.exists(result(n, 'fini')) and failed.get(n, 0) < 3]
                if not left:
                    raise Stopped('plus rien à jouer' if not failed else f'trois échecs de suite ({", ".join(failed)})')
                turn = longest_ago([n for n, _, e in left if e]) if all(e for _, _, e in left) else None
                name, words, endless = next(line for line in left if not line[2] or line[0] == turn)
                # One that fails holds back what comes after it: the learning needs the result of the series before it.
                code = self.play(name, words)
                if code == 0:
                    failed.pop(name, None)
                    if not endless:
                        write(result(name, 'fini'), '')
                    self.say(f'fini {name}')
                else:
                    failed[name] = failed.get(name, 0) + 1
                    said = [line for line in (read(result(name, 'erreurs.txt')) or read(result(name, 'txt'))).splitlines() if line.strip()]
                    self.say(f'ÉCHEC {failed[name]} de {name} (code {code}) : {said[-1] if said else ""}')
                    if failed[name] >= 3 and not endless:
                        raise Stopped(f'trois échecs de suite de {name}')
                    time.sleep(5)
        except Stopped as why:
            self.say(f'arrêt : {why}')
        except KeyboardInterrupt:
            self.say('arrêt : interrompu (session fermée, ordinateur éteint)')
        finally:
            for _, child in self.awake:
                child.terminate()


def run():
    os.makedirs(at('resultats'), exist_ok=True)
    with open(LOCK, 'a') as lock:
        try:
            fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            sys.exit('Les parties tournent déjà.')
        for name in ('SIGTERM', 'SIGHUP', 'SIGINT'):
            signal.signal(getattr(signal, name), signal.default_int_handler)
        # A game whose parent is gone becomes this process's own child, and is ended with the rest.
        ctypes.CDLL(None).prctl(36, 1, 0, 0, 0)
        for name in os.listdir(at('modeles')):
            write(at('reglages', name), read(at('modeles', name)).replace('/CHEMIN', HERE))
        Loop().run()


# ---- What the owner asks ----

def start():
    if running():
        return 'Les parties tournent déjà.'
    if os.path.exists(STOP):
        os.remove(STOP)
    os.makedirs(at('resultats'), exist_ok=True)
    words, before = [sys.executable, at('robots.py'), 'run'], len(read(LOG))
    named = ['systemd-run', '--user', f'--unit={UNIT}', '--collect', '--quiet', '-p', 'Nice=15', '-p', 'OOMPolicy=continue', '-p', 'KillMode=mixed', '-p', 'TimeoutStopSec=90',
             *(f'--setenv={k}={os.environ[k]}' for k in ('DISPLAY', 'WAYLAND_DISPLAY', 'XAUTHORITY', 'XDG_CURRENT_DESKTOP') if k in os.environ)]
    own = shutil.which('systemd-run') and subprocess.run([*named, *words], capture_output=True).returncode == 0
    if not own:
        # No user manager (a server reached from elsewhere, for example): a session of its own, which outlives the window.
        subprocess.Popen(['nice', '-n', '15', *words], start_new_session=True, stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    for _ in range(120):
        time.sleep(0.5)
        new = read(LOG)[before:]
        if ' arrêt : ' in new:
            break
        if ' début ' in new:
            return "C'est parti. Tu peux fermer cette fenêtre : les parties continuent."
    said = read(LOG)[before:].strip().splitlines()
    return "Les parties n'ont pas démarré. " + (said[-1] if said else "Le journal est vide.")


def stop():
    if not running():
        return 'Rien ne tourne.'
    write(STOP, '')
    for _ in range(240):
        time.sleep(0.5)
        if not running():
            return 'Arrêté. Les parties finies sont gardées, celles qui étaient en cours seront rejouées.'
    return "L'arrêt est demandé mais prend plus de deux minutes. Regarde de nouveau dans un moment."


def latest(journal):
    """How many games the build that wrote last has finished in it: what another one had begun is played again."""
    builds = []
    for line in read(journal).splitlines():
        try:
            row = json.loads(line)
            if row['game']['Outcome'] != 'crash':
                builds.append(row.get('build'))
        except (ValueError, KeyError, TypeError):
            pass
    return builds.count(builds[-1]) if builds else 0


def learning(loop):
    state = json.loads(read(at(loop, 'state.json'), '{}') or '{}')
    if not state:
        return []
    r = state['round']
    lines = [f'Meilleurs robots : {state["name"] or "ceux de départ"}. Tour {r} : {latest(at(loop, f"round-{r:03d}", "games.jsonl"))} parties jouées pour apprendre.']
    score = lambda c: f'{c["won"]} gagnées, {c["lost"]} perdues, {c["open"]} sans vainqueur' if c else 'en cours'
    for t in state.get('trials', [])[-5:]:
        said = {'won': f'gagné, devenu {t["gen"]}', 'lost': 'écarté'}.get(t['state'], 'en duel')
        lines.append(f'  Essai {t["number"]} : {said}. Contre {t["against"]} : {score(t["duel"])}.')
    tried = {t['round'] for t in state.get('trials', [])}
    for h in [h for h in state['history'] if h['round'] not in tried][-5:]:
        lines.append(f'  Tour {h["round"]} : {h["games"]} parties, ' + (f'{h["name"]} gardée.' if h['kept'] else 'pas de nouvelle génération.'))
    return lines


def status():
    lines, now, on = [], None, running()
    events = [line for line in read(LOG).splitlines() if line]
    if on:
        begun = [line for line in events if ' début ' in line]
        now = begun[-1].split(' début ')[1] if begun else None
    lines.append('LES PARTIES TOURNENT' if on else 'ARRÊTÉ')
    if not on and events:
        lines.append(f'Dernier message : {events[-1]}')
    if on and any("ATTENTION la mise en veille" in line for line in events[-60:]):
        lines.append("Attention : la mise en veille n'est pas bloquée. Mets-la sur « jamais » dans les réglages d'énergie.")
    lines.append('')
    for name, words, endless in queue():
        if name not in SERIES:
            continue
        planned = 2 * int(re.search(r'--pairs (\d+)', words).group(1))
        done = os.path.exists(result(name, 'fini'))
        mark = 'finie' if done else 'EN COURS' if name == now else 'à venir' if not games(name) else 'en pause'
        lines.append(f'{SERIES[name][0]} contre {SERIES[name][1]} : {mark}, {len(games(name))} parties sur {planned}')
        if games(name):
            lines.append(f'  {score(name)}')
    waiting = any(not os.path.exists(result(n, 'fini')) for n, _, endless in queue() if not endless)
    for loop, line, name in LEARNING:
        lines.append(f'Apprentissage {name} : {"EN COURS" if now == line else "après les séries ci-dessus" if waiting else "attend son tour" if on else "en pause"}')
        lines += ['  ' + said for said in learning(loop)]
    recent = recent_games()
    lines += ['', f'Parties en même temps : {jobs()}. Parties finies dans la dernière heure : {recent}. Disque libre : {shutil.disk_usage(HERE).free / 2 ** 30:.0f} Go.']
    return '\n'.join(lines)


def recent_games():
    """Counted from the kept games, so that the learning's own count too."""
    total, since = 0, time.time() - 3600
    for loop, _, _ in LEARNING:
        for folder, _, names in os.walk(at(loop)):
            total += sum(os.path.getmtime(os.path.join(folder, n)) > since for n in names if n.endswith('.json.gz'))
    if os.path.isdir(at('parties')):
        total += sum(e.stat().st_mtime > since for e in os.scandir(at('parties')) if e.name.endswith('.json.gz'))
    return total


def send():
    """The results, what was learned and the kept games, without the owner's name or paths."""
    os.makedirs(at('envois'), exist_ok=True)
    path, count = at('envois', f'robots-{time.strftime("%Y-%m-%d_%H-%M")}.zip'), 0
    hidden = [(HERE, '<dossier>'), (os.path.expanduser('~'), '<maison>')]
    with zipfile.ZipFile(path + '.tmp', 'w', zipfile.ZIP_DEFLATED) as out:
        for top in ('resultats', *(loop for loop, _, _ in LEARNING), 'parties', 'reglages', os.path.join('fenetre', 'parties')):
            for folder, _, names in os.walk(at(top)):
                for name in sorted(names):
                    file = os.path.join(folder, name)
                    inside = os.path.relpath(file, HERE)
                    if name.endswith('.json.gz'):
                        out.write(file, inside, zipfile.ZIP_STORED)
                        count += 1
                    elif not name.endswith('.tmp'):
                        text = read(file)
                        for word, instead in hidden:
                            text = text.replace(word, instead)
                        out.writestr(inside, text)
    os.replace(path + '.tmp', path)
    return path, count


def check():
    """Whether the pieces run on this machine; plays nothing."""
    good = True
    def told(what, right, why=''):
        nonlocal good
        good &= bool(right)
        print(('  OK      ' if right else '  ÉCHEC   ') + what + ('' if right else f' {why}'))
    try:
        import numpy
        told(f'Python {sys.version.split()[0]} et numpy {numpy.__version__}', True)
    except ImportError as error:
        told('Python et numpy', False, str(error))
    try:
        said = subprocess.run([TOOL, 'match', 'simulate', '--mode', 'rien'], capture_output=True, text=True, timeout=60, env={**os.environ, 'DOTNET_SYSTEM_GLOBALIZATION_INVARIANT': '1'})
        told('programme des parties', 'rien' in said.stdout + said.stderr, (said.stderr or said.stdout)[-300:])
    except (OSError, subprocess.TimeoutExpired) as error:
        told('programme des parties', False, str(error))
    try:
        # A 32-bit program: some systems cannot start one.
        subprocess.run([at('exehost', 'exehost')], stdin=subprocess.DEVNULL, capture_output=True, timeout=20)
        told('déplacements du jeu (programme 32 bits)', True)
    except subprocess.TimeoutExpired:
        told('déplacements du jeu (programme 32 bits)', True)
    except OSError as error:
        told('déplacements du jeu (programme 32 bits)', False, str(error))
    try:
        said = subprocess.run([at('fenetre', 'PartiesRobots'), '--verifier'], capture_output=True, text=True, timeout=60, env={**os.environ, 'DOTNET_SYSTEM_GLOBALIZATION_INVARIANT': '1'})
        told('fenêtre du logiciel', said.returncode == 0, (said.stderr or said.stdout)[-300:])
    except (OSError, subprocess.TimeoutExpired) as error:
        told('fenêtre du logiciel', False, str(error))
    told('données du jeu', os.path.exists(at('jeu', 'projects', 'lol_game_client', 'releases', '0.0.0.51', 'League of Legends.exe')))
    free = shutil.disk_usage(HERE).free / 2 ** 30
    told(f'place sur le disque ({free:.0f} Go libres)', free > settings()['libre_min_go'], f'il en faut plus de {settings()["libre_min_go"]}')
    return good


def set_jobs(text):
    if not text.isdigit():
        return 'Il faut un nombre.'
    write(at('reglages.json'), json.dumps({**settings(), 'jobs': int(text)}, indent=1))
    return f'{jobs()} parties en même temps' + (', au prochain démarrage.' if running() else '.')


def menu():
    said = ''
    while True:
        on = running()
        print('\033[2J\033[H' + 'PARTIES DE ROBOTS\n')
        print(status())
        print(f'\n  1  {"(tourne déjà)" if on else "Démarrer ou reprendre"}\n  2  Arrêter\n  3  Préparer un fichier à envoyer\n  4  Changer le nombre de parties en même temps\n  5  Fermer cette fenêtre'
              + (' (les parties continuent)' if on else ''))
        if said:
            print(f'\n{said}')
        print('\nTape un numéro puis Entrée : ', end='', flush=True)
        # Without an answer the page is drawn again, with the new scores.
        if not select.select([sys.stdin], [], [], 30)[0]:
            continue
        line = sys.stdin.readline()
        answer, said = line.strip(), ''
        if not line or answer == '5':
            return
        if answer == '1':
            print('Démarrage...', flush=True)
            said = start()
        elif answer == '2':
            print('Arrêt en cours, une minute au plus...', flush=True)
            said = stop()
        elif answer == '3':
            print('Préparation...', flush=True)
            path, count = send()
            said = f'Fichier prêt ({os.path.getsize(path) / 1e6:.0f} Mo, {count} parties) :\n{path}\nGlisse-le dans la discussion du projet. Rien ne part tout seul.'
            if shutil.which('xdg-open') and (os.environ.get('DISPLAY') or os.environ.get('WAYLAND_DISPLAY')):
                subprocess.Popen(['xdg-open', os.path.dirname(path)], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True)
        elif answer == '4':
            print(f'Combien (0 : choisi selon le PC, {len(os.sched_getaffinity(0))} au plus) ? ', end='', flush=True)
            said = set_jobs(sys.stdin.readline().strip())


def main():
    word, rest = (sys.argv[1] if len(sys.argv) > 1 else 'menu'), sys.argv[2:]
    if word == 'run':
        run()
    elif word == 'choose':
        choose()
    elif word == 'check':
        sys.exit(0 if check() else 1)
    elif word == 'jobs' and rest:
        print(set_jobs(rest[0]))
    elif word == 'send':
        print(send()[0])
    elif word in ('start', 'stop', 'status'):
        print({'start': start, 'stop': stop, 'status': status}[word]())
    elif word == 'menu':
        try:
            menu()
        except KeyboardInterrupt:
            pass
    else:
        sys.exit(__doc__)


if __name__ == '__main__':
    main()
