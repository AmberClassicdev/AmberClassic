r"""Builds the two Chinese language packs of the 1.0.0.150 player app (langue-zh_CN-150.zip, langue-zh_TW-150.zip) from the RADS archive.
usage: python build_chinese.py <workdir> <outdir>
<workdir> holds toc2.bin and RADS.json.zstd (build_langpacks.py fetches them). Needs: pip install numpy zstandard; curl.
Riot's live realm had no Chinese; its tournament realm (tmnt) did, with the same 1.0.0.150 executable (solution lol_game_client_sln 0.0.0.69).
Each zip holds projects/lol_game_client_zh_xx/releases/<release>/DATA (the language project, plus the realm's own zh files of the game that the
live game does not have) and projects/lol_game_client_zh_xx/air (the zh files of AIR 1.70). Every file is checked by MD5 against its release
manifest. Entries are stored, sorted and dated 1980-01-01, so every run on every PC gives the same bytes (the pins of LanguagePacks.Line.cs)."""
import concurrent.futures, hashlib, json, os, re, struct, subprocess, sys, threading, time, zipfile
import numpy as np
import zstandard

work, outdir = sys.argv[1:3]
CURL = os.environ.get('CURL', 'curl.exe' if os.name == 'nt' else 'curl')
URL = 'https://archive.org/download/league-of-legends-legacy-patch-system-conversions/RADS%2FBundles%2FRADS.bundle'
PACKS = {'zh_CN': '0.0.0.14', 'zh_TW': '0.0.0.6'}
GAME, AIR, LIVE = 'tmnt/projects/lol_game_client', 'tmnt/projects/lol_air_client', 'live/projects/lol_game_client'
RUN = 8 << 20
local = threading.local()

toc = np.fromfile(os.path.join(work, 'toc2.bin'), dtype=np.dtype([('id', '<u8'), ('u', '<u4'), ('c', '<u4')]))
offsets = np.zeros(len(toc), dtype=np.int64)
offsets[1:] = np.cumsum(toc['c'][:-1].astype(np.int64))
order = np.argsort(toc['id'], kind='stable')
ids = toc['id'][order]


def locate(chunk_id):
    i = np.searchsorted(ids, np.uint64(chunk_id))
    if i >= len(ids) or ids[i] != np.uint64(chunk_id):
        raise KeyError(hex(chunk_id))
    j = order[i]
    return int(offsets[j]), int(toc['c'][j]), int(toc['u'][j])


def fetch(start, length):
    for attempt in range(8):
        r = subprocess.run([CURL, '-sSL', '--max-time', '300', '-r', f'{start}-{start + length - 1}', URL], capture_output=True)
        if r.returncode == 0 and len(r.stdout) == length:
            return r.stdout
        time.sleep(1 + attempt)
    raise IOError(f'range {start}+{length}')


def inflate(data, size):
    if not hasattr(local, 'z'):
        local.z = zstandard.ZstdDecompressor()
    return local.z.decompress(data, max_output_size=size)


def runs_of(file_id):
    """The archive ranges of a file, each a run of neighbouring chunks."""
    start, packed, size = locate(file_id)
    chunks = inflate(fetch(start, packed), size)
    runs = []
    for k in range(0, len(chunks), 16):
        place = locate(int.from_bytes(chunks[k:k + 8], 'little'))
        if runs and runs[-1][-1][0] + runs[-1][-1][1] == place[0] and place[0] - runs[-1][0][0] < RUN:
            runs[-1].append(place)
        else:
            runs.append([place])
    return runs


def read_run(run):
    start = run[0][0]
    blob = fetch(start, run[-1][0] + run[-1][1] - start)
    return b''.join(inflate(blob[o - start:o - start + c], u) for o, c, u in run)


def parse_manifest(b):
    assert b[:4] == b'RLSM'
    p = 16
    count, = struct.unpack_from('<I', b, p); p += 4
    dirs = [struct.unpack_from('<5I', b, p + 20 * i) for i in range(count)]; p += 20 * count
    count, = struct.unpack_from('<I', b, p); p += 4
    files = [struct.unpack_from('<II16sIIIII', b, p + 44 * i) for i in range(count)]; p += 44 * count
    count, size = struct.unpack_from('<II', b, p); p += 8
    names = [s.decode('latin1') for s in b[p:p + size].split(b'\0')[:count]]
    parent = {j: i for i, (_, first, n, _, _) in enumerate(dirs) for j in range(first, first + n) if j != i}

    def folder(i):
        parts = []
        while i in parent:
            parts.append(names[dirs[i][0]])
            i = parent[i]
        return ''.join(part + '/' for part in reversed(parts))
    return [dict(path=folder(i) + names[f[0]], ver='.'.join(str(f[1] >> s & 255) for s in (24, 16, 8, 0)), md5=f[2].hex(), size=f[4])
            for i, d in enumerate(dirs) for f in files[d[3]:d[3] + d[4]]]


# 1. the archive's index: the zh files of the tmnt realm and the release manifests used
wanted = re.compile(rb'"path":"(tmnt/projects/lol_(game|air)_client[^"]*zh_(cn|tw)|(tmnt|live)/projects/lol_(game|air)_client/releases/[^/"]*/releasemanifest")', re.I)
index = {}
with open(os.path.join(work, 'RADS.json.zstd'), 'rb') as f:
    reader, rest = zstandard.ZstdDecompressor().stream_reader(f), b''
    for block in iter(lambda: reader.read(1 << 24), b''):
        *lines, rest = (rest + block).split(b'\n')
        for line in lines:
            if wanted.search(line):
                entry = json.loads(line)
                index[entry['path'].lower()] = int(entry['fileId'], 16)


def manifest(project, release):
    return parse_manifest(b''.join(map(read_run, runs_of(index[f'{project}/releases/{release}/releasemanifest'.lower()]))))


# 2. what each pack holds: (name in the zip, archive id, MD5, size)
live = {f['path'].lower() for f in manifest(LIVE, '0.0.0.133')}
game = [f for f in manifest(GAME, '0.0.0.55') if f['path'].lower() not in live]
air = manifest(AIR, '0.0.0.63')
os.makedirs(outdir, exist_ok=True)
for locale, release in PACKS.items():
    project = 'lol_game_client_' + locale.lower()
    base = f'projects/{project}/'
    entries = []
    for source, files, into in ((f'tmnt/projects/{project}', manifest(f'tmnt/projects/{project}', release), f'releases/{release}/'),
                                (GAME, [f for f in game if locale.lower() in f['path'].lower()], f'releases/{release}/'),
                                (AIR, [f for f in air if locale.lower() in f['path'].lower()], 'air/')):
        for f in files:
            path = f['path'] if into == 'air/' else re.sub('^data/', 'DATA/', f['path'], flags=re.I)
            entries.append((base + into + path, index[f"{source}/releases/{f['ver']}/files/{f['path']}".lower()], f['md5'], f['size']))
    entries.sort()
    target = os.path.join(outdir, f'langue-{locale}-150.zip')
    with concurrent.futures.ThreadPoolExecutor(24) as pool, zipfile.ZipFile(target + '.tmp', 'w', zipfile.ZIP_STORED) as z:
        waiting = [[pool.submit(read_run, run) for run in runs] for runs in list(pool.map(lambda e: runs_of(e[1]), entries))]
        for (name, _, md5, size), parts in zip(entries, waiting):
            data = b''.join(part.result() for part in parts)
            parts.clear()
            assert len(data) == size and hashlib.md5(data).hexdigest() == md5, name
            info = zipfile.ZipInfo(name, (1980, 1, 1, 0, 0, 0))
            info.create_system = 0
            info.external_attr = 0
            z.writestr(info, data)
    os.replace(target + '.tmp', target)
    digest = hashlib.sha256()
    with open(target, 'rb') as f:
        for block in iter(lambda: f.read(1 << 22), b''):
            digest.update(block)
    print(locale, len(entries), 'files', os.path.getsize(target), digest.hexdigest().upper(), sum(e[3] for e in entries), flush=True)
