"""Rebuilds one language pack of the 1.0.0.150 client bundle from the RADS archive (archive.org).
usage: langs.py <locale e.g. fr_FR> <release e.g. 0.0.0.99> <workdir with toc2.bin and RADS.json.zstd> <outdir>
Writes <outdir>/projects/lol_game_client_<xx_xx>/releases/<release>/<files of the releasemanifest>, every file checked by MD5."""
import sys, os, json, hashlib, struct, subprocess
import zstandard
import numpy as np

loc, rel, work, out = sys.argv[1:5]
low = loc.lower()
proj = 'lol_game_client_' + low
URL = "https://archive.org/download/league-of-legends-legacy-patch-system-conversions/RADS%2FBundles%2FRADS.bundle"
CURL = os.environ.get('CURL', 'curl')
DT = np.dtype([('id', '<u8'), ('u', '<u4'), ('c', '<u4')])
t = np.fromfile(os.path.join(work, 'toc2.bin'), dtype=DT)
off = np.zeros(len(t), dtype=np.int64)
off[1:] = np.cumsum(t['c'][:-1].astype(np.int64))
order = np.argsort(t['id'], kind='stable')
ids = t['id'][order]
z = zstandard.ZstdDecompressor()


def locate(cid):
    i = np.searchsorted(ids, np.uint64(cid))
    if i >= len(ids) or ids[i] != np.uint64(cid):
        raise KeyError(hex(cid))
    j = order[i]
    return int(off[j]), int(t['c'][j]), int(t['u'][j])


def fetch(start, length):
    for _ in range(8):
        r = subprocess.run([CURL, "-sSL", "--max-time", "900", "-r", f"{start}-{start+length-1}", URL], capture_output=True)
        if r.returncode == 0 and len(r.stdout) == length:
            return r.stdout
    raise IOError(f"range {start}+{length}")


def chunk(cid):
    o, c, u = locate(cid)
    d = z.decompress(fetch(o, c), max_output_size=u)
    assert len(d) == u
    return d


def file_chunks(fid):
    lst = chunk(fid)
    return [(int.from_bytes(lst[k:k+8], 'little'), int.from_bytes(lst[k+8:k+12], 'little') & 0xFFFFFFF) for k in range(0, len(lst), 16)]


def get_file(fid):
    locs = [(cid, size) + locate(cid) for cid, size in file_chunks(fid)]
    parts = []
    i = 0
    while i < len(locs):
        j = i
        while j + 1 < len(locs) and locs[j+1][2] == locs[j][2] + locs[j][3] and locs[j+1][2] - locs[i][2] < 48 << 20:
            j += 1
        start = locs[i][2]
        blob = fetch(start, locs[j][2] + locs[j][3] - start)
        for cid, size, o, c, u in locs[i:j+1]:
            d = z.decompress(blob[o-start:o-start+c], max_output_size=u)
            assert len(d) == size
            parts.append(d)
        i = j + 1
    return b''.join(parts)


def parse_rlsm(b):
    assert b[:4] == b'RLSM'
    p = 4
    p += 12
    nd, = struct.unpack_from('<I', b, p); p += 4
    dirs = [struct.unpack_from('<5I', b, p+20*i) for i in range(nd)]; p += 20*nd
    nf, = struct.unpack_from('<I', b, p); p += 4
    files = [struct.unpack_from('<II16sIIIII', b, p+44*i) for i in range(nf)]; p += 44*nf
    ns, sz = struct.unpack_from('<II', b, p); p += 8
    strs = [s.decode('latin1') for s in b[p:p+sz].split(b'\0')[:ns]]
    parent = {}
    for i, (n, ds, dc, fs, fc) in enumerate(dirs):
        for j in range(ds, ds+dc):
            if j != i:
                parent[j] = i

    def dpath(i):
        parts = []
        while i in parent:
            parts.append(strs[dirs[i][0]])
            i = parent[i]
        return '/'.join(reversed(parts))
    res = []
    for i, (n, ds, dc, fs, fc) in enumerate(dirs):
        dp = dpath(i)
        for k in range(fs, fs+fc):
            f = files[k]
            v = f[1]
            res.append(dict(path=(dp+'/' if dp else '')+strs[f[0]], ver='%d.%d.%d.%d' % (v >> 24, (v >> 16) & 255, (v >> 8) & 255, v & 255),
                            md5=f[2].hex(), size=f[4]))
    return res


prefix = ('live/projects/' + proj + '/').lower()
idx = {}
rd = zstandard.ZstdDecompressor().stream_reader(open(os.path.join(work, 'RADS.json.zstd'), 'rb'))
buf = b''
needle = prefix.encode()
for blk in iter(lambda: rd.read(1 << 24), b''):
    buf += blk
    lines = buf.split(b'\n')
    buf = lines.pop()
    for ln in lines:
        if needle in ln.lower():
            try:
                d = json.loads(ln)
            except Exception:
                continue
            idx[d['path'].lower()] = d
print('manifest lines:', len(idx), flush=True)
rm = idx[(prefix + 'releases/%s/releasemanifest' % rel).lower()]
files = parse_rlsm(get_file(int(rm['fileId'], 16)))
print('files:', len(files), sum(f['size'] for f in files), flush=True)
for f in files:
    dst = os.path.join(out, 'projects', proj, 'releases', rel, f['path'])
    if os.path.exists(dst) and os.path.getsize(dst) == f['size']:
        continue
    d = idx[(prefix + 'releases/%s/files/%s' % (f['ver'], f['path'])).lower()]
    data = get_file(int(d['fileId'], 16))
    assert len(data) == f['size'] and hashlib.md5(data).hexdigest() == f['md5'], f['path']
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    open(dst, 'wb').write(data)
    print('ok', f['path'], f['size'], flush=True)
print('DONE', loc, flush=True)
