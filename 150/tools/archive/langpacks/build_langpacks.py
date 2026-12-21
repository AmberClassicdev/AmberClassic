r"""Builds the ten language packs and the 11-language client bundle on the VPS.
usage: python build_langpacks.py <workdir> <outdir> <old_bundle_zip> <new_bundle_zip>
Needs: pip install numpy zstandard; curl.exe; langs.py beside this file. Safe to run again: finished steps are skipped.
Writes <outdir>\langue-<xx_XX>-150.zip (entries projects/lol_game_client_xx_yy/releases/<rel>/DATA/...), <new_bundle_zip> (old bundle + the packs
under patch-1.0.0.150-client-bundle/game/) and <outdir>\pins.json (size, sha256, unpacked bytes of each)."""
import sys, os, json, zipfile, hashlib, subprocess, shutil
from concurrent.futures import ThreadPoolExecutor

work, outdir, old_bundle, new_bundle = sys.argv[1:5]
here = os.path.dirname(os.path.abspath(__file__))
CURL = os.environ.get('CURL', 'curl.exe')
B = 'https://archive.org/download/league-of-legends-legacy-patch-system-conversions'
PACKS = {'de_DE': '0.0.0.95', 'el_GR': '0.0.0.21', 'en_GB': '0.0.0.96', 'es_ES': '0.0.0.95', 'fr_FR': '0.0.0.99',
         'ko_KR': '0.0.0.55', 'pl_PL': '0.0.0.84', 'pt_BR': '0.0.0.25', 'ro_RO': '0.0.0.36', 'tr_TR': '0.0.0.15'}
TOC_START, TOC_LEN, MAN_LEN = 257985425113, 621783296, 160749522
os.makedirs(work, exist_ok=True)
os.makedirs(outdir, exist_ok=True)


def curl(args, target, size):
    for _ in range(40):
        have = os.path.getsize(target) if os.path.exists(target) else 0
        if have == size:
            return
        a = [CURL, '-sSL', '--max-time', '3000'] + args(have) + ['-o', target]
        subprocess.run(a)
    assert os.path.getsize(target) == size, target


def sha256(path):
    h = hashlib.sha256()
    with open(path, 'rb') as f:
        for b in iter(lambda: f.read(1 << 22), b''):
            h.update(b)
    return h.hexdigest().upper()


# 1. the archive's table of contents and manifest
curl(lambda have: ['-C', str(have), B + '/RADS%2FManifests%2FRADS.json.zstd'] if have else [B + '/RADS%2FManifests%2FRADS.json.zstd'],
     os.path.join(work, 'RADS.json.zstd'), MAN_LEN)
toc = os.path.join(work, 'toc2.bin')
curl(lambda have: ['-r', f'{TOC_START}-{TOC_START + TOC_LEN - 1}', B + '/RADS%2FBundles%2FRADS.bundle'], toc, TOC_LEN)  # restarts whole
print('toc and manifest ready', flush=True)


# 2. each pack's files from the archive (every file MD5-checked by langs.py)
def fetch(item):
    loc, rel = item
    folder = os.path.join(work, 'packs', loc)
    if os.path.exists(os.path.join(folder, 'DONE')):
        return loc
    env = dict(os.environ, CURL=CURL)
    r = subprocess.run([sys.executable, os.path.join(here, 'langs.py'), loc, rel, work, folder], env=env)
    assert r.returncode == 0, loc
    open(os.path.join(folder, 'DONE'), 'w').write('ok')
    print('fetched', loc, flush=True)
    return loc


with ThreadPoolExecutor(3) as ex:
    list(ex.map(fetch, PACKS.items()))

# 3. one zip per pack (DATA in capitals, as the reference packs)
pins = {}
entries = {}
for loc in PACKS:
    folder = os.path.join(work, 'packs', loc)
    names = []
    for root, _, files in os.walk(os.path.join(folder, 'projects')):
        for f in files:
            full = os.path.join(root, f)
            rel = os.path.relpath(full, folder).replace('\\', '/').split('/')
            rel = [('DATA' if p.lower() == 'data' and i == 4 else p) for i, p in enumerate(rel)]
            names.append((full, '/'.join(rel)))
    names.sort(key=lambda x: x[1])
    entries[loc] = names
    zpath = os.path.join(outdir, f'langue-{loc}-150.zip')
    if not os.path.exists(zpath):
        tmp = zpath + '.tmp'
        with zipfile.ZipFile(tmp, 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as z:
            for full, name in names:
                z.write(full, name)
        os.replace(tmp, zpath)
    pins[loc] = dict(size=os.path.getsize(zpath), sha256=sha256(zpath), unpacked=sum(os.path.getsize(f) for f, _ in names))
    print('zip', loc, pins[loc], flush=True)

# 4. the bundle: the old zip plus every pack under patch-1.0.0.150-client-bundle/game/
if not os.path.exists(new_bundle):
    tmp = new_bundle + '.tmp'
    shutil.copyfile(old_bundle, tmp)
    with zipfile.ZipFile(tmp, 'a', zipfile.ZIP_DEFLATED, compresslevel=6) as z:
        have = set(z.namelist())
        for loc in PACKS:
            for full, name in entries[loc]:
                arc = 'patch-1.0.0.150-client-bundle/game/' + name
                assert arc not in have, arc
                z.write(full, arc)
    os.replace(tmp, new_bundle)
with zipfile.ZipFile(new_bundle) as z:
    infos = z.infolist()
    bundle = dict(size=os.path.getsize(new_bundle), sha256=sha256(new_bundle), entries=len(infos), unpacked=sum(i.file_size for i in infos))
print('bundle', bundle, flush=True)
json.dump(dict(packs=pins, bundle=bundle), open(os.path.join(outdir, 'pins.json'), 'w'), indent=1)
print('DONE')
