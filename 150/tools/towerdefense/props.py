"""Isole les objets décoratifs d'une carte (torches, chariots, maisons, statues...) : morceaux qui se touchent, hors végétation."""
import os
import pickle
import sys
import numpy as np
from scipy import ndimage
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
import nvr
from kits import components, grid, scene_dir

GREENERY = ("tree01_md", "tree02_", "foliage", "flower", "mushroom", "wallofgrass", "drybush", "shrinevine", "plant01", "rock_lane", "grass", "web", "vine", "leaves", "moss")


def extract(level, out):
    n = nvr.load(os.path.join(scene_dir(level), "room.nvr"))
    v, height, _ = grid(os.path.join(level, "AIPath.aimesh_ngrid"))
    parts, boxes = [], []
    for mat, vert, tri in components(n):
        _, kind, flags, tex = nvr.material(n.mats[mat])
        tex = tex.lower()
        p = np.ascontiguousarray(vert[:, :12]).view("<f4")
        size = np.ptp(p, axis=0)
        if kind or flags & 1 or tex.startswith(GREENERY) or size.max() > 1300 or size.max() < 8:
            continue
        parts.append((tex, kind, vert, tri))
        boxes.append(np.r_[p.min(0) - 6, p.max(0) + 6])
    b = np.array(boxes)
    a, c = [], []
    for i in range(len(b)):
        hit = np.nonzero(((b[:, :3] <= b[i, 3:]) & (b[:, 3:] >= b[i, :3])).all(1))[0]
        a += [i] * len(hit)
        c += hit.tolist()
    _, lab = connected_components(coo_matrix((np.ones(len(a)), (a, c)), shape=(len(b),) * 2), directed=False)
    res = []
    for k in range(lab.max() + 1):
        ids = np.nonzero(lab == k)[0]
        lo, hi = b[ids, :3].min(0) + 6, b[ids, 3:].max(0) - 6
        tris = sum(len(parts[i][3]) for i in ids)
        if tris < 30 or (hi - lo).max() < 60 or (hi - lo).max() > 1500:
            continue
        mid = (lo + hi) / 2
        r, q = int((mid[2] - v[2]) / v[6]), int((mid[0] - v[0]) / v[6])
        base = float(height[r, q]) if 0 <= r < v[8] and 0 <= q < v[7] else float(lo[1])
        x, z = np.meshgrid(np.arange(lo[0], hi[0] + 25, 50) - mid[0], np.arange(lo[2], hi[2] + 25, 50) - mid[2])
        res.append(dict(level=level, id=k, origin=(mid[0], min(base, lo[1] + 30), mid[2]), cells=np.c_[x.ravel(), z.ravel()], parts=[parts[i] for i in ids], tris=tris,
                        size=(hi - lo).round().tolist()))
    pickle.dump(res, open(out, "wb"))
    return res


if __name__ == "__main__":
    print(len(extract(sys.argv[1], sys.argv[2])), "objets")
