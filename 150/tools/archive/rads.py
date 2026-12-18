import json, os, sys, subprocess, numpy as np, zstandard

URL = "https://archive.org/download/league-of-legends-legacy-patch-system-conversions/RADS%2FBundles%2FRADS.bundle"
TOC = "/tmp/pb/toc2.bin"
DT = np.dtype([('id', '<u8'), ('u', '<u4'), ('c', '<u4')])

_t = np.fromfile(TOC, dtype=DT)
_off = np.zeros(len(_t), dtype=np.int64)
_off[1:] = np.cumsum(_t['c'][:-1].astype(np.int64))
_order = np.argsort(_t['id'], kind='stable')
_ids = _t['id'][_order]
_z = zstandard.ZstdDecompressor()


def locate(cid):
    i = np.searchsorted(_ids, np.uint64(cid))
    if i >= len(_ids) or _ids[i] != np.uint64(cid):
        raise KeyError(hex(cid))
    j = _order[i]
    return int(_off[j]), int(_t['c'][j]), int(_t['u'][j])


def fetch(start, length):
    for _ in range(6):
        r = subprocess.run(["curl", "-sSL", "--max-time", "600", "-r", f"{start}-{start+length-1}", URL],
                           capture_output=True)
        if r.returncode == 0 and len(r.stdout) == length:
            return r.stdout
    raise IOError(f"range {start}+{length}")


def chunk(cid):
    o, c, u = locate(cid)
    d = _z.decompress(fetch(o, c), max_output_size=u)
    assert len(d) == u
    return d


def file_chunks(file_id):
    lst = chunk(file_id)
    out = []
    for k in range(0, len(lst), 16):
        cid = int.from_bytes(lst[k:k+8], 'little')
        size = int.from_bytes(lst[k+8:k+12], 'little') & 0xFFFFFFF
        out.append((cid, size))
    return out


def get_file(file_id, expect_size=None):
    parts = []
    locs = [(cid, size) + locate(cid) for cid, size in file_chunks(file_id)]
    # group contiguous chunks into one range request
    i = 0
    while i < len(locs):
        j = i
        while j + 1 < len(locs) and locs[j+1][2] == locs[j][2] + locs[j][3] and locs[j+1][2] - locs[i][2] < 64 << 20:
            j += 1
        start = locs[i][2]
        blob = fetch(start, locs[j][2] + locs[j][3] - start)
        for cid, size, o, c, u in locs[i:j+1]:
            d = _z.decompress(blob[o-start:o-start+c], max_output_size=u)
            assert len(d) == size, (hex(cid), len(d), size)
            parts.append(d)
        i = j + 1
    data = b"".join(parts)
    if expect_size is not None:
        assert len(data) == expect_size, (len(data), expect_size)
    return data


if __name__ == "__main__":
    fid, out = sys.argv[1], sys.argv[2]
    data = get_file(int(fid, 16))
    os.makedirs(os.path.dirname(out) or ".", exist_ok=True)
    open(out, "wb").write(data)
    print(len(data))
