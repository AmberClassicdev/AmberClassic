#!/usr/bin/env python3
"""
The game client on Linux, to watch the bots play: a Windows program, run by Proton (the same umu-launcher and GE-Proton as the 150 player for Linux).

    jeu.py etat                      one line of JSON: whether it is ready, and what installing it takes
    jeu.py installer                 lines '<percent> <words for the window>'; run again, it goes on where it was cut off
    jeu.py <client>.exe <words>      what 'match watch' starts in the client's place (AMBERLINE_WATCH_LAUNCHER); returns when the game is closed
    jeu.py fermer                    ends the game, and nothing else that Wine or Proton runs

Everything is in ~/.local/share/parties-robots-jeu, away from the folder of the games, whose size is limited: client/ (game/ and air/), umu/, the Proton
folder and a prefix of its own, so that a game being played with the 150 player is never closed. The client comes from that player when it is installed here, else
from files.amberclassic.dev. Every download is checked against the sum written here.
"""
import fcntl, hashlib, json, os, re, shutil, signal, subprocess, sys, tarfile, threading, time, zipfile

HOME = os.path.expanduser('~')
DATA = os.environ.get('XDG_DATA_HOME') or os.path.join(HOME, '.local', 'share')
KIT = os.path.join(DATA, 'parties-robots-jeu')
PLAYER = os.path.join(DATA, 'amberline-150')
CLIENT, PREFIX, READY = (os.path.join(KIT, n) for n in ('client', 'prefix', 'pret'))
PROTON = 'GE-Proton11-12'
EXE = 'League of Legends.exe'
EXE_SHA = '0f830c6438f24270fdfaea9702d20e6692fc7afee94ba048ad264a2c2e3ba1f0'
UMU_FILE = ('https://github.com/Open-Wine-Components/umu-launcher/releases/download/1.4.4/umu-launcher-1.4.4-zipapp.tar', 430080,
            'eb590691841f7fad3fc3ad8fd5db4ccb87849fe7948e62b28ece7a4ee48cc851')
PROTON_FILE = (f'https://github.com/GloriousEggroll/proton-ge-custom/releases/download/{PROTON}/{PROTON}-x86_64.tar.gz', 566859228,
               '0595159e417c3dbbfb7cc3ae0d3ed15a617cc607aa23ef756ea79029d7af5d70')
CLIENT_FILE = ('https://files.amberclassic.dev/patch-1.0.0.150-client-bundle.zip', 2610703841, '7a25847d79f761c05bb40db27ee05fb984b19f39dc84c36b6dc47a1f26c329aa')
MAPS = ('Map1', 'Map3', 'Map8', 'Map10')
# Room for the downloads beside what is unpacked, and what the games of the bots need left on the disk.
ROOM = 20


class Failed(Exception):
    pass


def say(percent, words):
    print(f'{percent} {words}', flush=True)


def sha(path):
    with open(path, 'rb') as file:
        return hashlib.file_digest(file, 'sha256').hexdigest()


def player_client():
    """The client that the 150 player installed on this machine: (the client's folder, its English texts, the AIR client), or None."""
    root = os.path.join(PLAYER, 'prefix', 'drive_c')
    for folder, folders, names in os.walk(root):
        if folder == root and 'windows' in folders:
            folders.remove('windows')
        if EXE not in names or not all(os.path.isdir(os.path.join(folder, 'LEVELS', m)) for m in MAPS) or sha(os.path.join(folder, EXE)) != EXE_SHA:
            continue
        texts, air, above = folder if os.path.exists(os.path.join(folder, 'DATA', 'Menu', 'fontconfig_en_US.txt')) else None, None, folder
        while above != root and (texts is None or air is None):
            releases = os.path.join(above, 'projects', 'lol_game_client_en_us', 'releases')
            if texts is None and os.path.isdir(releases):
                texts = next((os.path.join(releases, r) for r in sorted(os.listdir(releases)) if os.path.exists(os.path.join(releases, r, 'DATA', 'Menu', 'fontconfig_en_US.txt'))), None)
            if air is None and os.path.isdir(os.path.join(above, 'air', 'assets', 'images', 'champions')):
                air = os.path.join(above, 'air')
            above = os.path.dirname(above)
        if texts and air:
            return folder, texts, air
    return None


def state():
    ready = os.path.exists(READY) and os.path.exists(os.path.join(CLIENT, 'game', EXE)) and os.path.exists(os.path.join(KIT, PROTON, 'proton')) and os.path.exists(os.path.join(KIT, 'umu', 'umu-run'))
    missing = [name for name in ('python3', 'curl') if not shutil.which(name)]
    found = None if ready else player_client()
    return {'pret': ready, 'joueur': found is not None, 'air': os.path.join(CLIENT, 'air') if ready else found[2] if found else '', 'manque': missing}


# ---- Installing ----

def fetch(source, name, first, last, words):
    address, size, right = source
    path = os.path.join(KIT, 'dl', name)
    for attempt in range(4):
        have = os.path.getsize(path) if os.path.exists(path) else 0
        if have < size:
            child = subprocess.Popen(['curl', '-fsSL', '--connect-timeout', '20', '--speed-limit', '1000', '--speed-time', '60', '-C', str(have), '-o', path, address], stderr=subprocess.PIPE, text=True)
            while child.poll() is None:
                time.sleep(0.5)
                have = os.path.getsize(path) if os.path.exists(path) else 0
                say(first + (last - first) * have // size, f'{words} : {have / 1e9:.1f} Go sur {size / 1e9:.1f}.' if size > 1e8 else f'{words}.')
            error = child.stderr.read().strip()
            have = os.path.getsize(path) if os.path.exists(path) else 0
        if have >= size:
            say(last, f'{words} : contrôle du fichier.')
            if have == size and sha(path) == right:
                return path
            # Never installed: taken again from its start, once.
            os.remove(path)
            error = "le fichier reçu n'est pas celui attendu"
            if attempt:
                break
        time.sleep(3)
    raise Failed(f'{words} : échec ({error}). Vérifie la connexion, puis recommence : le téléchargement reprendra où il en était.')


def unpack_tar(path, target):
    with tarfile.open(path) as archive:
        archive.extractall(target, filter='tar')


def copy(source, target):
    """Takes no room on Bazzite's own file system: the copy shares the blocks until one side is written."""
    done = subprocess.run(['cp', '-a', '--reflink=auto', source, target], capture_output=True, text=True)
    if done.returncode:
        raise Failed(f'copie impossible : {done.stderr.strip()[-300:]}')


def unpack_client(path, target):
    with zipfile.ZipFile(path) as archive:
        entries = [e for e in archive.infolist() if not e.is_dir()]
        total, done, told = sum(e.file_size for e in entries), 0, 0
        for entry in entries:
            parts = entry.filename.replace('\\', '/').split('/')
            if '..' in parts or parts[0] == '' or len(parts) < 3:
                raise Failed('archive du jeu inattendue')
            out = os.path.join(target, *parts[1:])
            os.makedirs(os.path.dirname(out), exist_ok=True)
            with archive.open(entry) as source, open(out, 'wb') as file:
                shutil.copyfileobj(source, file, 1 << 20)
            done += entry.file_size
            if time.time() - told > 0.5:
                told = time.time()
                say(62 + 13 * done // total, f'Décompression du jeu : {done / 1e9:.1f} Go sur {total / 1e9:.1f}.')


def place_client():
    if os.path.isdir(CLIENT):
        return
    fresh = CLIENT + '.nouveau'
    shutil.rmtree(fresh, ignore_errors=True)
    os.makedirs(fresh)
    found = player_client()
    if found:
        say(30, 'Copie du jeu depuis le joueur 150 installé sur ce PC.')
        game, texts, air = found
        copy(game, os.path.join(fresh, 'game'))
        copy(air, os.path.join(fresh, 'air'))
        archive = None
    else:
        archive = fetch(CLIENT_FILE, 'client.zip', 25, 61, 'Téléchargement du jeu')
        unpack_client(archive, fresh)
        releases = os.path.join(fresh, 'game', 'projects', 'lol_game_client_en_us', 'releases')
        texts = os.path.join(releases, sorted(os.listdir(releases))[0])
    # The client reads its texts beside itself.
    if os.path.abspath(texts) != os.path.join(fresh, 'game') and not os.path.exists(os.path.join(fresh, 'game', 'DATA', 'Menu', 'fontconfig_en_US.txt')):
        copy(os.path.join(texts, 'DATA') + '/.', os.path.join(fresh, 'game', 'DATA') + '/')
    if sha(os.path.join(fresh, 'game', EXE)) != EXE_SHA or not os.path.exists(os.path.join(fresh, 'game', 'DATA', 'Menu', 'fontconfig_en_US.txt')):
        raise Failed("le jeu posé n'est pas complet")
    os.rename(fresh, CLIENT)
    if archive:
        os.remove(archive)


def step(first, last, seconds, words, *program):
    """A step with no size to count: the bar moves with the time."""
    done, since = [], time.time()
    thread = threading.Thread(target=lambda: done.append(wine(*program)))
    thread.start()
    while thread.is_alive():
        say(min(last - 1, first + int((last - first) * (time.time() - since) / seconds)), words)
        thread.join(1)
    return done[0] if done else 1


def tail():
    try:
        with open(os.path.join(KIT, 'umu.log'), encoding='utf-8', errors='replace') as file:
            return ' '.join(file.read().splitlines()[-3:])[-400:]
    except FileNotFoundError:
        return ''


def install():
    os.makedirs(os.path.join(KIT, 'dl'), exist_ok=True)
    lock = open(os.path.join(KIT, 'verrou'), 'a')
    try:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
    except BlockingIOError:
        raise Failed('une installation est déjà en cours')
    now = state()
    if now['pret']:
        return
    if now['manque']:
        raise Failed(f'il manque {" et ".join(now["manque"])} sur ce système')
    free = shutil.disk_usage(KIT).free / 1e9 + sum(e.stat().st_size for e in os.scandir(os.path.join(KIT, 'dl'))) / 1e9
    if not os.path.isdir(CLIENT) and free < ROOM:
        raise Failed(f'il reste {free:.0f} Go sur le disque, il en faut {ROOM}')
    if not os.path.exists(os.path.join(KIT, 'umu', 'umu-run')):
        unpack_tar(fetch(UMU_FILE, 'umu.tar', 0, 1, 'Téléchargement de ce qui fait tourner le jeu sous Linux'), KIT)
    if not os.path.isdir(os.path.join(KIT, PROTON)):
        if os.path.exists(os.path.join(PLAYER, PROTON, 'proton')):
            say(5, 'Copie de Proton depuis le joueur 150 installé sur ce PC.')
            copy(os.path.join(PLAYER, PROTON), os.path.join(KIT, PROTON + '.nouveau'))
            os.rename(os.path.join(KIT, PROTON + '.nouveau'), os.path.join(KIT, PROTON))
        else:
            path = fetch(PROTON_FILE, 'proton.tar.gz', 1, 20, 'Téléchargement de Proton, qui fait tourner le jeu sous Linux')
            say(21, 'Décompression de Proton.')
            fresh = os.path.join(KIT, 'proton.nouveau')
            shutil.rmtree(fresh, ignore_errors=True)
            unpack_tar(path, fresh)
            os.rename(os.path.join(fresh, os.listdir(fresh)[0]), os.path.join(KIT, PROTON))
            shutil.rmtree(fresh)
            os.remove(path)
    place_client()
    step(76, 90, 240, 'Préparation de Proton. La première fois, il télécharge encore une partie de lui-même.', r'C:\windows\system32\cmd.exe', '/c', 'ver')
    if not os.path.exists(os.path.join(PREFIX, 'system.reg')):
        raise Failed(f"Proton n'a pas pu se préparer. {tail()}")
    link = os.path.join(PREFIX, 'drive_c', 'jeu')
    if not os.path.islink(link):
        os.symlink(CLIENT, link)
    dll = os.path.join(PREFIX, 'drive_c', 'windows', 'syswow64', 'd3dx9_39.dll')
    def own():
        with open(dll, 'rb') as file:
            return b'Wine builtin DLL' not in file.read(4096)
    if not os.path.exists(dll) or not own():
        # Wine's own leaves the game's panels white; this one comes from Microsoft.
        step(91, 99, 120, "Ajout d'un fichier DirectX de Microsoft, dont le jeu a besoin.", 'winetricks', '-q', 'd3dx9_39')
        if not os.path.exists(dll) or not own():
            raise Failed(f"le fichier DirectX n'a pas pu être ajouté. {tail()}")
    with open(READY, 'w') as file:
        file.write('1\n')
    say(100, 'Le jeu est prêt.')


# ---- Running ----

def wine(*program, folder=None):
    """Through umu, with the player's own settings; a Windows program is named by its Windows path."""
    environment = {k: v for k, v in os.environ.items() if k not in ('PYTHONHOME', 'PYTHONPATH', 'PYTHONNOUSERSITE', 'PYTHONDONTWRITEBYTECODE', 'TMPDIR', 'TEMP', 'TMP', 'LD_LIBRARY_PATH')}
    environment |= {'WINEPREFIX': PREFIX, 'GAMEID': 'umu-default', 'PROTONPATH': os.path.join(KIT, PROTON), 'PROTON_VERB': 'waitforexitandrun', 'PROTON_USE_WINED3D': '1', 'PROTON_USE_XALIA': '0',
                    'WINEDLLOVERRIDES': 'winemenubuilder.exe=d;d3dx9_39=n,b;d3d9=n,b'}
    with open(os.path.join(KIT, 'umu.log'), 'w') as log:
        return subprocess.run(['python3', os.path.join(KIT, 'umu', 'umu-run'), *program], cwd=folder or HOME, env=environment, stdin=subprocess.DEVNULL, stdout=log, stderr=log).returncode


def ours():
    """The processes of this prefix, and no other's."""
    found, mark = [], f'WINEPREFIX={PREFIX}'.encode()
    for pid in filter(str.isdigit, os.listdir('/proc')):
        try:
            with open(f'/proc/{pid}/environ', 'rb') as file:
                values = file.read().split(b'\0')
        except OSError:
            continue
        if int(pid) != os.getpid() and any(v == mark or v.startswith(mark + b'/') for v in values):
            found.append(int(pid))
    return found


def close():
    for sign in (signal.SIGTERM, signal.SIGKILL):
        for pid in ours():
            try:
                os.kill(pid, sign)
            except ProcessLookupError:
                pass
        for _ in range(20):
            if not ours():
                return
            time.sleep(0.25)


def whole_screen(game):
    """
    Without a size of its own the client opens in 1024x768: it gets the screen's (AMBERLINE_ECRAN, set by the window). A size the screen
    does not offer makes it fall back to 1024x768 by itself. What is chosen later in the game's options stays.
    """
    size = re.fullmatch(r'(\d{4})x(\d{3,4})', os.environ.get('AMBERLINE_ECRAN', ''))
    path, text = os.path.join(game, 'DATA', 'CFG', 'game.cfg'), ''
    if os.path.exists(path):
        with open(path, encoding='latin-1', newline='') as file:
            text = file.read()
    if not size or re.search(r'(?mi)^\s*Width\s*=', text):
        return
    lines = f'[General]\r\nWidth={size[1]}\r\nHeight={size[2]}\r\n'
    text = re.sub(r'\[General\]\s*', lambda _: lines, text, count=1) if '[General]' in text else lines + text
    with open(path, 'w', encoding='latin-1', newline='') as file:
        file.write(text)


def launch(client, words):
    game = os.path.dirname(os.path.abspath(client))
    if game != os.path.join(CLIENT, 'game'):
        raise Failed(f'{client} : ce n\'est pas le jeu installé par ce programme')
    whole_screen(game)
    code = wine(rf'C:\jeu\game\{EXE}', *words, folder=game)
    if code:
        print(tail(), file=sys.stderr)
    return code


def main(words):
    try:
        if words == ['etat']:
            print(json.dumps(state()))
        elif words == ['installer']:
            install()
        elif words == ['fermer']:
            close()
        elif words and words[0].endswith('.exe'):
            return launch(words[0], words[1:])
        else:
            print(__doc__, file=sys.stderr)
            return 2
    except (Failed, OSError, tarfile.TarError, zipfile.BadZipFile) as error:
        print(f'ERREUR {error}', flush=True)
        return 1
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
