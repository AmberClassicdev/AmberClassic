import json, os, sys, hashlib, subprocess, concurrent.futures as cf, zstandard
sys.path.insert(0, '/tmp/pbtool')
import rads

OUT = '/tmp/lol150/files'
GAP = 256 << 10
MAXR = 48 << 20

idx = {}
for l in open('/tmp/pb/live_all.jsonl'):
    d = json.loads(l)
    idx[d['path'].lower()] = d
files = json.load(open('/tmp/pb/rm133.json'))
for f in files:
    d = idx[('live/projects/lol_game_client/releases/%s/files/%s' % (f['ver'], f['path'])).lower()]
    f['fid'] = int(d['fileId'], 16)

todo = [f for f in files if not (os.path.exists(os.path.join(OUT, f['path'])) and os.path.getsize(os.path.join(OUT, f['path'])) == f['size'])]
print('a faire', len(todo), flush=True)


def ranges(items):
    """items: list of (key, off, csize). Coalesce into range requests."""
    items = sorted(items, key=lambda x: x[1])
    groups, cur = [], []
    for it in items:
        if cur and (it[1] - (cur[-1][1] + cur[-1][2]) > GAP or it[1] + it[2] - cur[0][1] > MAXR):
            groups.append(cur); cur = []
        cur.append(it)
    if cur:
        groups.append(cur)
    return groups


def fetch_group(g):
    start = g[0][1]
    end = max(o + c for _, o, c in g)
    blob = rads.fetch(start, end - start)
    z = zstandard.ZstdDecompressor()
    return {k: z.decompress(blob[o - start:o - start + c], max_output_size=1 << 28) for k, o, c in g}


def run(groups, label):
    res = {}
    with cf.ThreadPoolExecutor(8) as ex:
        for n, r in enumerate(ex.map(fetch_group, groups)):
            res.update(r)
            if n % 50 == 0:
                print(label, n, '/', len(groups), flush=True)
    return res


# 1) chunk lists
fids = {f['fid'] for f in todo}
lists = run(ranges([(fid,) + rads.locate(fid)[:2] for fid in fids]), 'listes')
# 2) data chunks
need = {}
for f in todo:
    lst = lists[f['fid']]
    f['chunks'] = [(int.from_bytes(lst[k:k+8], 'little'), int.from_bytes(lst[k+8:k+12], 'little') & 0xFFFFFFF) for k in range(0, len(lst), 16)]
    for cid, _ in f['chunks']:
        need[cid] = True
tot = sum(rads.locate(c)[1] for c in need)
print('morceaux', len(need), 'compresse %.2f Go' % (tot / 1e9), flush=True)

done = bad = 0
groups = ranges([(cid,) + rads.locate(cid)[:2] for cid in need])
# process in slices to bound memory
SL = 200
for s in range(0, len(groups), SL):
    data = run(groups[s:s+SL], 'donnees %d-%d/%d' % (s, s+SL, len(groups)))
    for f in todo:
        if f.get('ok') or not all(c in data or c in f.get('have', {}) for c, _ in f['chunks']):
            for c, _ in f['chunks']:
                if c in data:
                    f.setdefault('have', {})[c] = data[c]
            continue
        h = f.setdefault('have', {})
        for c, _ in f['chunks']:
            if c in data:
                h[c] = data[c]
        b = b''.join(h[c] for c, _ in f['chunks'])
        f.pop('have')
        p = os.path.join(OUT, f['path'])
        os.makedirs(os.path.dirname(p), exist_ok=True)
        open(p, 'wb').write(b)
        f['ok'] = True
        done += 1
        if len(b) != f['size'] or hashlib.md5(b).hexdigest() != f['md5']:
            bad += 1
            print('MD5/TAILLE KO', f['path'], flush=True)
    print('ecrits', done, 'ko', bad, flush=True)
print('FIN ecrits', done, 'ko', bad, 'restants', sum(1 for f in todo if not f.get('ok')), flush=True)
