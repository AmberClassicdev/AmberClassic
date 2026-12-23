"""Découpe les bosquets et les rochers d'une carte du client en morceaux réutilisables, un par îlot infranchissable de sa grille."""
import collections
import os
import pickle
import struct
import numpy as np
from scipy import ndimage
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
import nvr


def scene_dir(level):
    return os.path.join(level, next(x for x in os.listdir(level) if x.lower() == "scene"))


def grid(path):
    b = open(path, "rb").read()
    o = 1 if b[0] == 2 else 3
    v = struct.unpack_from("<7f2I", b, o)
    a = np.frombuffer(b, np.uint8, v[7] * v[8] * 56, o + 36).reshape(v[8], v[7], 56)
    return v, a[:, :, :4].copy().view("<f4")[:, :, 0], a[:, :, 50] & 2 > 0


def components(n):
    """Objets connexes du décor : (matériau, sommets, triangles), pour les maillages à 36 octets par sommet."""
    need = collections.defaultdict(int)
    for m in n.meshes:
        need[m["p0"][0]] = max(need[m["p0"][0]], m["p0"][1] + m["p0"][2])
    by = collections.defaultdict(list)
    for m in n.meshes:
        if len(n.vbs[m["p0"][0]]) == 36 * need[m["p0"][0]]:
            by[m["mat"]].append(m)
    for mat, meshes in by.items():
        verts, tris, base = [], [], 0
        for m in meshes:
            vb, _, _, ib, fi, ic = m["p0"]
            i = np.frombuffer(n.ibs[ib], "<u2")[fi:fi + ic].astype(int)
            lo, hi = i.min(), i.max()
            verts.append(np.frombuffer(n.vbs[vb], np.uint8).reshape(-1, 36)[lo:hi + 1])
            tris.append(i - lo + base)
            base += hi + 1 - lo
        verts, tris = np.concatenate(verts), np.concatenate(tris).reshape(-1, 3)
        pos = np.ascontiguousarray(verts[:, :12]).view("<f4")
        _, weld = np.unique(np.round(pos).astype(int), axis=0, return_inverse=True)
        e = weld.ravel()[tris]
        k = e.max() + 1
        _, label = connected_components(coo_matrix((np.ones(2 * len(e)), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 2]])), shape=(k, k)), directed=False)
        t = label[e[:, 0]]
        order = np.argsort(t, kind="stable")
        tris, t = tris[order], t[order]
        cut = np.r_[0, np.nonzero(np.diff(t))[0] + 1, len(t)]
        for a, b in zip(cut[:-1], cut[1:]):
            used, inv = np.unique(tris[a:b], return_inverse=True)
            yield mat, verts[used], inv.reshape(-1, 3)


def extract(level, out, grow=110):
    n = nvr.load(os.path.join(scene_dir(level), "room.nvr"))
    v, height, wall = grid(os.path.join(level, "AIPath.aimesh_ngrid"))
    cell = v[6]
    label, count = ndimage.label(wall)
    # Chaque objet va à l'îlot le plus proche, à moins de « grow » unités.
    dist, near = ndimage.distance_transform_edt(~wall, return_indices=True)
    kits = {}
    edge = set(np.unique(np.r_[label[0], label[-1], label[:, 0], label[:, -1]]))
    for mat, vert, tri in components(n):
        name, kind, flags, tex = nvr.material(n.mats[mat])
        if kind == 1 or flags & 1:
            continue
        pos = np.ascontiguousarray(vert[:, :12]).view("<f4")
        c = (pos.min(0) + pos.max(0)) / 2
        if max(np.ptp(pos, axis=0)) > 1500:
            continue
        r, q = int((c[2] - v[2]) / cell), int((c[0] - v[0]) / cell)
        if not (0 <= r < v[8] and 0 <= q < v[7]) or dist[r, q] * cell > grow:
            continue
        k = label[near[0][r, q], near[1][r, q]]
        if k not in edge:
            kits.setdefault(k, []).append((tex.lower(), kind, vert, tri))
    res = []
    for k, parts in kits.items():
        m = label == k
        ring = ndimage.binary_dilation(m, iterations=3) & ~wall
        ys, xs = np.nonzero(m)
        cx, cz = v[0] + (xs.mean() + .5) * cell, v[2] + (ys.mean() + .5) * cell
        base = float(np.median(height[ring])) if ring.any() else float(np.median(height[m]))
        cells = np.c_[v[0] + (xs + .5) * cell - cx, v[2] + (ys + .5) * cell - cz]
        res.append(dict(level=level, id=int(k), origin=(cx, base, cz), cells=cells, parts=parts, tris=sum(len(p[3]) for p in parts)))
    pickle.dump(res, open(out, "wb"))
    return res


if __name__ == "__main__":
    import sys
    for kit in extract(sys.argv[1], sys.argv[2]):
        c = kit["cells"]
        tex = collections.Counter()
        for p in kit["parts"]:
            tex[p[0]] += len(p[3])
        print(kit["id"], [round(z) for z in kit["origin"]], "taille", np.ptp(c, axis=0).round().tolist(), len(c), "tri", kit["tris"], [f"{a[:14]}:{b}" for a, b in tex.most_common(5)])
