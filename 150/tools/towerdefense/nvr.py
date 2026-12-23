"""room.nvr 9.1 (décor d'une carte du client 1.0.0.150) : lecture et écriture."""
import struct
import numpy as np

BIG = 3.4028234663852886e38


def cstr(raw):
    return raw.split(b"\0")[0].decode("latin1")


class Nvr:
    pass


def load(path):
    b = open(path, "rb").read()
    n = Nvr()
    assert b[:4] == b"NVR\0" and struct.unpack_from("<HH", b, 4) == (9, 1), "seul le format 9.1 est lu"
    mats, vbs, ibs, meshes, nodes = struct.unpack_from("<5i", b, 8)
    o = 28
    n.mats = [b[o + i * 2988:o + (i + 1) * 2988] for i in range(mats)]
    o += mats * 2988
    n.vbs, n.ibs, n.meshes = [], [], []
    for _ in range(vbs):
        size, = struct.unpack_from("<i", b, o)
        n.vbs.append(b[o + 4:o + 4 + size])
        o += 4 + size
    for _ in range(ibs):
        size, fmt = struct.unpack_from("<ii", b, o)
        assert fmt == 101
        n.ibs.append(b[o + 8:o + 8 + size])
        o += 8 + size
    for _ in range(meshes):
        v = struct.unpack_from("<ii10fi12i", b, o)
        o += 100
        n.meshes.append(dict(mat=v[12], p0=v[13:19], p1=v[19:25]))
    n.nodes = [struct.unpack_from("<6f4i", b, o + 40 * i) for i in range(nodes)]
    assert o + 40 * nodes == len(b)
    return n


def material(raw):
    """(nom, type, drapeaux, première texture)"""
    kind, flags = struct.unpack_from("<iI", raw, 260)
    return cstr(raw[:260]), kind, flags, cstr(raw[284:544])


def make_material(name, texture, kind=0, flags=0):
    raw = bytearray(2988)
    raw[:len(name)] = name.encode()
    struct.pack_into("<iI", raw, 260, kind, flags)
    raw[284:284 + len(texture)] = texture.encode()
    return bytes(raw)


def save(path, mats, chunks):
    """chunks : liste de (matériau, sommets float32/uint8 en (n, 36) octets, triangles (m, 3)). Un morceau = un maillage du fichier."""
    vbs, ibs, meshes = [], [], []
    # Tampons : un par lot de sommets de moins de 60 000 ; tampon simple (position seule) à part.
    groups, cur, size = [], [], 0
    for c in sorted(chunks, key=lambda c: c[0]):
        assert len(c[1]) < 60000
        if cur and size + len(c[1]) > 60000:
            groups.append(cur)
            cur, size = [], 0
        cur.append(c)
        size += len(c[1])
    if cur:
        groups.append(cur)
    k = len(groups)
    simple_v, simple_i = [], []
    for g, group in enumerate(groups):
        vv, ii, fv, fi = [], [], 0, 0
        for mat, v, t in group:
            pos = np.ascontiguousarray(v[:, :12]).view("<f4")
            lo, hi = pos.min(0), pos.max(0)
            part = (fv, len(v))
            tri = (fi, t.size)
            c = (lo + hi) / 2
            meshes.append(((-100, 0, *c, float(np.linalg.norm(hi - lo) / 2), *lo, *hi, mat, g, *part, g, *tri, k + g, *part, k + g, *tri), c))
            vv.append(v)
            ii.append((t.ravel() + fv).astype("<u2"))
            fv += len(v)
            fi += t.size
        vbs.append(np.concatenate(vv).tobytes())
        ibs.append(np.concatenate(ii).tobytes())
        simple_v.append(np.concatenate(vv)[:, :12].tobytes())
        simple_i.append(ibs[-1])
    vbs += simple_v
    ibs += simple_i
    order, nodes = [], []

    def box(ids):
        if not ids:
            return (BIG,) * 3 + (-BIG,) * 3
        b = np.array([meshes[i][0][6:12] for i in ids])
        return (*b[:, :3].min(0), *b[:, 3:].max(0))

    def split(ids, depth):
        """Rend le nœud ; ses enfants sont écrits avant lui, quatre à la suite."""
        first = len(order)
        if len(ids) <= 8 or depth >= 6:
            order.extend(ids)
            return (*box(ids), first, len(ids), -1, 0)
        c = np.array([meshes[i][1] for i in ids])
        mx, mz = np.median(c[:, 0]), np.median(c[:, 2])
        quads = [[], [], [], []]
        for i, p in zip(ids, c):
            quads[(p[0] > mx) + 2 * (p[2] > mz)].append(i)
        kids = [split(q, depth + 1) for q in quads]
        at = len(nodes)
        nodes.extend(kids)
        return (*box(ids), first, len(ids), at, 4)

    root = split(list(range(len(meshes))), 0)
    nodes.append(root)
    with open(path, "wb") as f:
        f.write(b"NVR\0" + struct.pack("<HH5i", 9, 1, len(mats), len(vbs), len(ibs), len(meshes), len(nodes)))
        for m in mats:
            f.write(m)
        for v in vbs:
            f.write(struct.pack("<i", len(v)) + v)
        for i in ibs:
            f.write(struct.pack("<ii", len(i), 101) + i)
        for i in order:
            f.write(struct.pack("<ii10fi12i", *meshes[i][0]))
        for n in nodes:
            f.write(struct.pack("<6f4i", *n))
    return len(meshes), len(nodes)
