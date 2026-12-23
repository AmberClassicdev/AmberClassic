"""
Fabrique une carte de tower defense pour le client 1.0.0.150 à partir d'un plan (plans.py) et du dossier LEVELS du client :
décor (room.nvr), textures du sol, grille de déplacement, minicarte, objets de la scène. Le dossier du client n'est que lu.

    python3 build.py <LEVELS du client> <kits1.pkl> <plan> <dossier de sortie MapN>
    python3 build.py <LEVELS du client> <kits1.pkl> <plan> --image sortie.png     (vue de dessus seulement)
"""
import io
import os
import pickle
import re
import shutil
import struct
import sys
import numpy as np
from PIL import Image
from scipy import ndimage
import nvr
import plans
from kits import scene_dir

FLOOR = 50.0                                   # hauteur du sol
X0, Z0, SPAN = -18.0, -12.0, 12800.0           # carré peint, un peu plus grand que la grille (190..12764 x 223..12625)
TILES, TILE_PX = 4, 2048
STEP = 8.0                                     # pas des masques
N = int(SPAN / STEP)


ROCKS = [37, 46, 69, 39, 64, 51, 200, 43]
BUSHES = [530, 526, 456, 453, 543, 492, 499, 471]
TORCHES = [121, 60, 12, 110]


FIRE = "Data/Particles/Fire_Cauldron.troy"


def noise(seed, size, cells):
    """Bruit lisse entre 0 et 1 sur un carré de size x size."""
    rng = np.random.default_rng(seed)
    out = np.zeros((size, size), np.float32)
    amp = 1.0
    for _ in range(3):
        g = rng.random((cells + 3, cells + 3), dtype=np.float32)
        c = np.linspace(1, cells + 1, size, dtype=np.float32)
        out += amp * ndimage.map_coordinates(g, np.meshgrid(c, c, indexing="ij"), order=1)
        amp, cells = amp / 2, cells * 2
    out -= out.min()
    return out / out.max()


def smooth(a, lo, hi):
    t = np.clip((a - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def to_px(p):
    return (np.asarray(p, float) - (X0, Z0)) / STEP


def path_points(anchors, radius=260.0, step=20.0):
    """Suite de points du chemin, avec les angles arrondis."""
    a = np.asarray(anchors, float)
    pts = [a[0]]
    for i in range(1, len(a) - 1):
        d1, d2 = a[i - 1] - a[i], a[i + 1] - a[i]
        l1, l2 = np.linalg.norm(d1), np.linalg.norm(d2)
        r = min(radius, l1 / 2, l2 / 2)
        p, q = a[i] + d1 / l1 * r, a[i] + d2 / l2 * r
        for t in np.linspace(0, 1, 9):
            pts.append((1 - t) ** 2 * p + 2 * t * (1 - t) * a[i] + t * t * q)
    pts.append(a[-1])
    pts = np.array(pts)
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]
    t = np.arange(0, s[-1], step)
    return np.c_[np.interp(t, s, pts[:, 0]), np.interp(t, s, pts[:, 1])], s[-1]


class Build:
    def __init__(self, levels, kits, plan):
        self.levels, self.plan = levels, plan
        self.kits = {k["id"]: k for k in pickle.load(open(kits, "rb"))}
        self.props = {k["id"]: k for k in pickle.load(open(kits.replace("kits", "props"), "rb"))}
        self.textures = {}
        self.masks()
        self.place()

    def tex(self, rel):
        if rel not in self.textures:
            folder, name = os.path.split(rel)
            folder = os.path.join(scene_dir(os.path.join(self.levels, folder)), "Textures")
            real = next(f for f in os.listdir(folder) if f.lower() == name.lower())
            self.textures[rel] = np.asarray(Image.open(os.path.join(folder, real)).convert("RGBA"))
        return self.textures[rel]

    def masks(self):
        self.paths = [path_points(p) for p in self.plan["paths"]]
        free = np.ones((N, N), bool)
        for pts, _ in self.paths:
            ij = np.round(to_px(pts)).astype(int).clip(0, N - 1)
            free[ij[:, 1], ij[:, 0]] = False
        self.dpath = (ndimage.distance_transform_edt(free) * STEP).astype(np.float32)
        z, x = np.mgrid[0:N, 0:N].astype(np.float32) * STEP
        x += X0
        z += Z0
        play = np.full((N, N), -1e9, np.float32)
        for x1, z1, x2, z2, r in self.plan["areas"]:       # rectangles arrondis, distance signée (positive dedans)
            qx, qz = np.abs(x - (x1 + x2) / 2) - ((x2 - x1) / 2 - r), np.abs(z - (z1 + z2) / 2) - ((z2 - z1) / 2 - r)
            d = np.hypot(np.maximum(qx, 0), np.maximum(qz, 0)) + np.minimum(np.maximum(qx, qz), 0) - r
            play = np.maximum(play, -d)
        play += (noise(3, N, 24) - .5) * 260
        self.play = np.maximum(play, 330 - self.dpath)
        for stem in ("HQ_T1", "HQ_T2"):                          # place nette autour des nexus
            a, c = self.plan["objects"][stem]
            self.play = np.maximum(self.play, 620 - np.hypot(x - a, z - c))
        self.lights = []
        for x1, z1, r in self.plan.get("islands", []):
            self.play = np.minimum(self.play, np.hypot(x - x1, z - z1) - r + (noise(9, N, 40) - .5) * 60)

    def place(self):
        """Bosquets posés dans la partie fermée, au plus près de son bord."""
        rng = np.random.default_rng(self.plan.get("seed", 1))
        c = 50.0
        n = int(SPAN / c)
        k = int(c / STEP + .5)
        idx = (np.arange(n) * c / STEP + 3).astype(int).clip(0, N - 1)
        closed = self.play[np.ix_(idx, idx)]
        taken = closed > 20
        ids = [i for i in self.plan["groves"] if i in self.kits]
        self.placed = []
        spots = np.argwhere((closed < -150) & (closed > -1700))
        spots = spots[np.argsort(-closed[spots[:, 0], spots[:, 1]] + rng.random(len(spots)) * 500)]
        order = 0
        for r, q in spots:
            if taken[r, q]:
                continue
            for _ in range(3):
                kit = self.kits[ids[order % len(ids)]]
                order += 1
                a = rng.random() * 2 * np.pi
                ca, sa = np.cos(a), np.sin(a)
                cells = kit["cells"] @ np.array([[ca, sa], [-sa, ca]])
                i = r + np.round(cells[:, 1] / c).astype(int)
                j = q + np.round(cells[:, 0] / c).astype(int)
                if i.min() < 0 or j.min() < 0 or i.max() >= n or j.max() >= n:
                    continue
                if taken[i, j].mean() > .04:
                    continue
                taken[i, j] = True
                self.placed.append((kit, a, X0 + (q + .5) * c, Z0 + (r + .5) * c))
                break
        self.decorate(rng)
        for number, x, z, turn in self.plan.get("props", []):
            self.placed.append((self.props[number], np.radians(turn), x, z))
        grove = np.zeros((N, N), np.float32)
        for kit, a, x, z in self.placed:
            ca, sa = np.cos(a), np.sin(a)
            p = to_px(kit["cells"] @ np.array([[ca, sa], [-sa, ca]]) + (x, z)).astype(int)
            for dy in range(-4, 5):
                for dx in range(-4, 5):
                    grove[(p[:, 1] + dy).clip(0, N - 1), (p[:, 0] + dx).clip(0, N - 1)] = 1
        self.rise = self.relief()
        self.shade = ndimage.gaussian_filter(grove, 14)

    def relief(self):
        """Le terrain monte autour de la partie jouable : un talus raide, puis des collines."""
        out = -self.play
        bank = 130 * smooth(out, 25, 150)
        hill = 330 * smooth(out, 150, 1500) * (.55 + .9 * noise(21, N, 9))
        i = np.arange(N) * STEP
        rim = smooth(np.minimum(i, SPAN - STEP - i), 100, 700)           # plat au bord du carré, où commence la bande extérieure
        hill = hill * rim * rim[:, None]
        bank = bank * rim * rim[:, None]
        return ndimage.gaussian_filter((bank + hill).astype(np.float32), 3)

    def height(self, x, z):
        return ndimage.map_coordinates(self.rise, [(np.asarray(z, float) - Z0) / STEP, (np.asarray(x, float) - X0) / STEP], order=1, mode="nearest")

    def decorate(self, rng):
        """Lisière de rochers, de buissons et de torches ; braseros et panneaux aux deux bouts des chemins."""
        done, self.posts = [], []
        for r, q in rng.permutation(np.argwhere((self.play > -60) & (self.play < -10))):
            x, z = X0 + q * STEP, Z0 + r * STEP
            if self.dpath[r, q] < 330 or any((x - a) ** 2 + (z - b) ** 2 < c * c for a, b, c in done):
                continue
            pick = rng.random()
            number = rng.choice(ROCKS if pick < .5 else BUSHES if pick < .85 else TORCHES)
            done.append((x, z, 260 if pick < .5 else 170))
            self.placed.append((self.props[number], rng.random() * 2 * np.pi, x, z))
        for pts, _ in self.paths:
            for at, ahead, numbers in ((pts[14], pts[18], (240, 240)), (pts[-22], pts[-26], (240, 240))):
                d = (ahead - at) / np.linalg.norm(ahead - at)
                side = np.array([-d[1], d[0]])
                for k, number in zip((-1, 1), numbers):
                    self.placed.append((self.props[number], 0, *(at + side * k * 265)))
                    self.posts.append((*(at + side * k * 265), 90))
                    self.lights.append((*(at + side * k * 265), 88))

    # ---- sol peint
    def ground(self, size, x0, z0, span):
        """Image du sol (ligne 0 = nord) pour le carré donné."""
        t = (np.arange(size, dtype=np.float32) + .5) * (span / size)
        x, z = x0 + t, z0 + span - t
        xi, zi = np.meshgrid(x, z)

        def at(mask):
            return ndimage.map_coordinates(mask, [(zi - Z0) / STEP, (xi - X0) / STEP], order=1, mode="nearest")

        def tiled(name, scale):
            a = self.tex(name)[:, :, :3]
            h, w = a.shape[:2]
            k = max(1, int(span / size * w / scale))
            if k > 1:                                       # vue réduite : moyenne avant de prendre les points
                a = ndimage.uniform_filter(a.astype(np.float32), (k, k, 1), mode="wrap")
            return a[np.ix_((-z / scale * h).astype(int) % h, (x / scale * w).astype(int) % w)].astype(np.float32)

        if not hasattr(self, "_n"):
            self._n = noise(11, N, 14), noise(12, N, 90), noise(13, N, 300)
        n1, n2, n3 = (at(m) for m in self._n)
        style = self.plan["style"]
        out = tiled(style["grass"], 900) * (1 - (m := smooth(n1, .45, .65))[..., None])
        out += tiled(style["grass2"], 1100) * m[..., None]
        out *= (.86 + .3 * n2)[..., None]
        d = at(self.dpath) + (n2 - .5) * 70 + (n3 - .5) * 50
        margin = 1 - smooth(d, 195, 255)
        stone = 1 - smooth(d, 150, 172)
        out += (tiled(style["dirt"], 700) * style.get("dirt_gain", 1) - out) * margin[..., None]
        out += (tiled(style["road"], 620) * style.get("road_gain", 1) - out) * stone[..., None]
        out *= (1 - .45 * np.exp(-((d - 172) / 16) ** 2))[..., None]      # ombre au bord des dalles
        p = at(self.play) + (n3 - .5) * 60
        closed = 1 - smooth(p, -90, 20)
        out += (tiled(style["wild"], 900) * style.get("wild_gain", .5) - out) * closed[..., None]
        bank = smooth(-p, 5, 60) * (1 - smooth(-p, 130, 240))
        out += (tiled(style["dirt"], 500) * style.get("bank_gain", .75) - out) * (bank * .8)[..., None]
        out *= (1 - .5 * np.clip(at(self.shade), 0, 1))[..., None]
        return np.clip(out * style.get("gain", 1.5), 0, 255).astype(np.uint8)

    def glow(self, x, z):
        """Lueur chaude des braseros, cuite dans les couleurs des sommets (bleu, vert, rouge ; ajoutée à la texture)."""
        g = np.zeros(len(x))
        for a, b, _ in self.lights:
            g += np.exp(-((x - a) ** 2 + (z - b) ** 2) / 300.0 ** 2)
        return (np.clip(g, 0, 1)[:, None] * (16, 58, 110, 0)).astype(np.uint8)

    # ---- géométrie
    def chunks(self, handed):
        mats, index, buckets = [], {}, {}

        def mat(name, texture, kind=0, flags=0):
            if name not in index:
                index[name] = len(mats)
                mats.append(nvr.make_material(name, texture, kind, flags))
            return index[name]

        out = []
        q, w = 40, SPAN / TILES
        for r in range(TILES):
            for c in range(TILES):
                g = np.linspace(0, 1, q + 1)
                u, v = [a.ravel() for a in np.meshgrid(g, g)]
                f = np.zeros((u.size, 8), "<f4")
                f[:, 0], f[:, 1], f[:, 2] = X0 + (c + u) * w, FLOOR, Z0 + (r + v) * w
                f[:, 1] += self.height(f[:, 0], f[:, 2])
                k = 40.0
                gx = (self.height(f[:, 0] + k, f[:, 2]) - self.height(f[:, 0] - k, f[:, 2])) / (2 * k)
                gz = (self.height(f[:, 0], f[:, 2] + k) - self.height(f[:, 0], f[:, 2] - k)) / (2 * k)
                f[:, 3:6] = np.c_[-gx, np.ones(len(gx)), -gz] / np.sqrt(1 + gx * gx + gz * gz)[:, None]
                e = .5 / TILE_PX
                f[:, 6], f[:, 7] = e + u * (1 - 2 * e), e + (1 - v) * (1 - 2 * e)
                vert = np.c_[f.view(np.uint8).reshape(-1, 32), self.glow(f[:, 0], f[:, 2])]
                i = (np.arange(q)[:, None] * (q + 1) + np.arange(q)).ravel()
                a, b, cc, dd = i, i + 1, i + q + 1, i + q + 2
                tri = np.r_[np.c_[a, cc, b], np.c_[b, cc, dd]]          # vers le haut dans le repère direct x, y, z
                out.append((mat(f"td_ground_{r}{c}", f"td_ground_{r}{c}.dds", 0, 1), vert, tri if handed > 0 else tri[:, ::-1]))
        # Bande sombre autour du carré peint, pour que le vide ne se voie pas au bord.
        wild = mat("td_wild", "td_wild.dds", 0, 1)
        for i in range(-2, 6):
            for j in range(-2, 6):
                if 0 <= i < 4 and 0 <= j < 4:
                    continue
                x1, z1, w = X0 + i * SPAN / 4, Z0 + j * SPAN / 4, SPAN / 4
                f = np.zeros((4, 8), "<f4")
                f[:, 0], f[:, 1], f[:, 2], f[:, 4] = [x1, x1 + w, x1, x1 + w], 0, [z1, z1, z1 + w, z1 + w], 1
                f[:, 1] = FLOOR + self.height(f[:, 0].clip(X0, X0 + SPAN), f[:, 2].clip(Z0, Z0 + SPAN))
                f[:, 6], f[:, 7] = f[:, 0] / 900, -f[:, 2] / 900
                tri = np.array([[0, 2, 1], [1, 2, 3]])
                out.append((wild, np.c_[f.view(np.uint8).reshape(-1, 32), np.zeros((4, 4), np.uint8)], tri if handed > 0 else tri[:, ::-1]))
        for kit, a, x, z in self.placed:
            ca, sa = np.cos(a), np.sin(a)
            rot = np.array([[ca, sa], [-sa, ca]])
            for tex, kind, vert, tri in kit["parts"]:
                if tex == "wallofgrass.dds":
                    continue
                f = np.ascontiguousarray(vert[:, :32]).view("<f4").copy()
                f[:, [0, 2]] = (f[:, [0, 2]] - (kit["origin"][0], kit["origin"][2])) @ rot + (x, z)
                f[:, 1] += FLOOR - kit["origin"][1] + self.height(f[:, 0], f[:, 2]).astype("<f4")
                f[:, [3, 5]] = f[:, [3, 5]] @ rot
                full = np.c_[f.view(np.uint8).reshape(-1, 32), vert[:, 32:36]]
                key = (mat("td_" + tex.split(".")[0], tex, kind), int(f[:, 0].mean() // 1600), int(f[:, 2].mean() // 1600))
                buckets.setdefault(key, []).append((full, tri))
        for (m, _, _), parts in buckets.items():
            vv, tt, base = [], [], 0
            for v, t in parts:
                if base + len(v) > 50000:
                    out.append((m, np.concatenate(vv), np.concatenate(tt)))
                    vv, tt, base = [], [], 0
                vv.append(v)
                tt.append(t + base)
                base += len(v)
            out.append((m, np.concatenate(vv), np.concatenate(tt)))
        return mats, out

    def effects(self):
        """Flammes des braseros, et effets de la Faille (torches, cristaux) qui accompagnent les morceaux qu'on lui a pris."""
        still = "-2147483648 0 0 0"
        out = [(FIRE, x, FLOOR + h + float(self.height([x], [z])[0]), z, still) for x, z, h in self.lights]
        source = []
        for line in open(os.path.join(self.levels, "Map1", "Particles.dat"), encoding="latin1"):
            p = line.split()
            if len(p) == 8 and "Water" not in p[0]:
                source.append((p[0].replace("\\", "/"), *map(float, p[1:4]), " ".join(p[4:])))
        for kit, a, x, z in self.placed:
            ca, sa = np.cos(a), np.sin(a)
            ox, oy, oz = kit["origin"]
            for name, px, py, pz, rest in source:
                d = np.array([px - ox, pz - oz])
                if np.abs(kit["cells"] - d).max(1).min() > (60 if "size" in kit else 110):
                    continue
                q = d @ np.array([[ca, sa], [-sa, ca]]) + (x, z)
                out.append((name, q[0], py - oy + FLOOR + float(self.height([q[0]], [q[1]])[0]), q[1], rest))
        return out

    # ---- vue de dessus
    def top(self, size, density=1.6):
        img = self.ground(size, X0, Z0, SPAN).astype(np.float32)
        depth = np.full(size * size, -1e9, np.float32)
        flat = img.reshape(-1, 3)
        rng = np.random.default_rng(5)
        px = SPAN / size
        for kit, a, x, z in self.placed:
            rot = np.array([[np.cos(a), np.sin(a)], [-np.sin(a), np.cos(a)]])
            for tex, kind, vert, tri in kit["parts"]:
                if tex == "wallofgrass.dds":
                    continue
                f = np.ascontiguousarray(vert[:, :32]).view("<f4")
                p = f[:, :3].astype(float) - kit["origin"]
                p[:, [0, 2]] = p[:, [0, 2]] @ rot + (x, z)
                t = p[tri]
                area = np.linalg.norm(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]), axis=1) / 2
                count = np.minimum(np.ceil(area / px / px * density * 2).astype(int) + 1, 4000)
                which = np.repeat(np.arange(len(tri)), count)
                b = rng.random((len(which), 2))
                b[b.sum(1) > 1] = 1 - b[b.sum(1) > 1]
                w = np.c_[1 - b.sum(1), b][:, :, None]
                q = (t[which] * w).sum(1)
                uv = (f[tri][which][:, :, 6:8] * w).sum(1)
                im = self.tex("Map1/" + tex)
                col = im[(uv[:, 1] * im.shape[0]).astype(int) % im.shape[0], (uv[:, 0] * im.shape[1]).astype(int) % im.shape[1]]
                ok = col[:, 3] > 100
                i = ((Z0 + SPAN - q[:, 2]) / px).astype(int)
                j = ((q[:, 0] - X0) / px).astype(int)
                ok &= (i >= 0) & (j >= 0) & (i < size) & (j < size)
                k = (i * size + j)[ok]
                y = q[ok, 1].astype(np.float32)
                np.maximum.at(depth, k, y)
                top = y >= depth[k] - 1
                flat[k[top]] = col[ok][top][:, :3] * (.75 + np.clip(y[top, None], 0, 400) / 900)
        return np.clip(img * 1.6, 0, 255).astype(np.uint8)

    # ---- grille de déplacement
    def navgrid(self, source, target):
        b = bytearray(open(source, "rb").read())
        o = 1 if b[0] == 2 else 3
        minx, _, minz, _, _, _, cell, nx, nz = struct.unpack_from("<7f2I", b, o)
        o += 36
        a = np.frombuffer(b, np.uint8, nx * nz * 56, o).reshape(nz, nx, 56).copy()
        xi = ((minx + (np.arange(nx) + .5) * cell - X0) / STEP).astype(int).clip(0, N - 1)
        zi = ((minz + (np.arange(nz) + .5) * cell - Z0) / STEP).astype(int).clip(0, N - 1)
        wall = self.play[np.ix_(zi, xi)] < 0
        level = (FLOOR + self.rise[np.ix_(zi, xi)]).astype("<f4")
        a[:, :, 0:4] = level[:, :, None].copy().view(np.uint8).reshape(nz, nx, 4)
        a[:, :, 50:52] = 0
        a[:, :, 50] = np.where(wall, 2 | 64, 0)                      # infranchissable, mais on voit à travers
        a[:, :, 44:48] = 0
        a[:, :, 52:56] = 255                                         # pas de repère d'itinéraire
        b[o:o + a.size] = a.tobytes()
        o += a.size
        sx, sz = struct.unpack_from("<II", b, o)
        dx, dz = struct.unpack_from("<ff", b, o + 8)
        gx, gz = np.meshgrid(minx + np.arange(sx) * dx, minz + np.arange(sz) * dz)
        b[o + 16:o + 16 + sx * sz * 4] = (FLOOR + self.height(gx, gz)).astype("<f4").tobytes()
        open(target, "wb").write(b)
        self.wall = wall
        return wall


# Soleil un peu chaud, plus fort que celui du client (les couleurs de ce fichier sont lues bleu, vert, rouge).
SUN = """sun4.bmp sunglow.bmp
SunColor1 190 218 232
SunColor2 190 218 232
SunColor3 190 218 232
SunColor4 190 218 232
SunColor5 190 218 232
SkyColor1 112 110 112
SkyColor2 112 110 112
SunImageColor 160 160 60
GlowColor 50 30 0
SunSize\t 15000
GlowSize 200000
Position 255 35
InitialTime 14.67""".replace("\n", "\r\n")


def dds(img):
    """DXT1 avec toutes ses réductions."""
    im = Image.fromarray(img)
    levels, w = [], im.width
    while w >= 1:
        f = io.BytesIO()
        im.resize((w, w), Image.BOX if w < im.width else Image.NEAREST).save(f, "DDS", pixel_format="DXT1")
        levels.append(f.getvalue())
        w //= 2
    head = bytearray(levels[0][:128])
    struct.pack_into("<I", head, 8, struct.unpack_from("<I", head, 8)[0] | 0x20000)
    struct.pack_into("<I", head, 28, len(levels))
    struct.pack_into("<I", head, 108, 0x401008)
    return bytes(head) + b"".join(x[128:] for x in levels)


def move_object(folder, stem, x, z):
    """Déplace un objet de la scène (les deux fichiers .sco et .scb), posé à la même hauteur au-dessus du sol nouveau."""
    files = {f.lower(): f for f in os.listdir(folder)}
    path = os.path.join(folder, files[stem.lower() + ".sco"])
    text = open(path, encoding="latin1", newline="").read()
    center = np.array(re.search(r"CentralPoint=\s*(\S+) (\S+) (\S+)", text).groups(), float)
    lines = text.splitlines(keepends=True)
    at = next(i for i, l in enumerate(lines) if l.startswith("Verts="))
    count = int(lines[at].split("=")[1])
    low = min(float(l.split()[1]) for l in lines[at + 1:at + 1 + count])
    d = np.array([x - center[0], FLOOR - low, z - center[2]])
    for i, l in enumerate(lines):
        if l.startswith("CentralPoint=") or at < i <= at + count:
            head, body = ("CentralPoint= ", l[13:]) if l.startswith("Central") else ("", l)
            end = l[len(l.rstrip("\r\n")):]
            lines[i] = head + " ".join(f"{v:.4f}" for v in np.array(body.split(), float) + d) + end
    replace(path, "".join(lines).encode("latin1"))
    path = os.path.join(folder, files[stem.lower() + ".scb"])
    b = bytearray(open(path, "rb").read())
    major, minor = struct.unpack_from("<HH", b, 8)
    nv, = struct.unpack_from("<i", b, 140)
    o = 148 + (4 if major >= 2 else 0)
    add = lambda at, n: struct.pack_into(f"<{3 * n}f", b, at, *(np.frombuffer(b, "<f4", 3 * n, at).reshape(-1, 3) + d).ravel())
    add(o, 1)
    o += 24
    kind = 0
    if (major, minor) == (3, 2):
        kind, = struct.unpack_from("<i", b, o)
        o += 4
    add(o, nv)
    add(o + 12 * nv + (4 * nv if kind == 1 else 0), 1)
    replace(path, bytes(b))


def replace(path, data):
    """Nouveau fichier : la copie du client peut être faite de liens durs."""
    if os.path.exists(path):
        os.remove(path)
    with open(path, "wb") as f:
        f.write(data)


def handedness(levels):
    """Sens des triangles du client : +1 si (b-a)x(c-a) suit la normale."""
    n = nvr.load(os.path.join(scene_dir(os.path.join(levels, "Map3")), "room.nvr"))
    s = 0
    for m in n.meshes[:200]:
        vb, fv, vc, ib, fi, ic = m["p0"]
        v = np.frombuffer(n.vbs[vb], np.uint8).reshape(-1, 36)[:, :24].copy().view("<f4")
        t = v[np.frombuffer(n.ibs[ib], "<u2")[fi:fi + ic].astype(int).reshape(-1, 3)]
        c = np.cross(t[:, 1, :3] - t[:, 0, :3], t[:, 2, :3] - t[:, 0, :3])
        s += np.sign((c * t[:, 0, 3:]).sum(1)).sum()
    print("sens des triangles", s)
    return s


def main():
    levels, kits, plan, target = sys.argv[1:5]
    b = Build(levels, kits, plans.PLANS[plan])
    print(plan, "chemins :", [round(l) for _, l in b.paths], "bosquets :", len(b.placed), "triangles :", sum(k["tris"] for k, *_ in b.placed))
    if target == "--image":
        Image.fromarray(b.top(1400)).save(sys.argv[5])
        return
    assert not os.path.exists(target), "le dossier de sortie existe déjà"
    source = os.path.join(levels, "Map3")
    shutil.copytree(source, target)
    scene = scene_dir(target)
    b.navgrid(os.path.join(source, "AIPath.aimesh_ngrid"), os.path.join(target, "AIPath.aimesh_ngrid"))
    mats, chunks = b.chunks(handedness(levels))
    print("room.nvr :", nvr.save(os.path.join(scene, "room.nvr"), mats, chunks), "maillages, nœuds ;", sum(len(c[2]) for c in chunks), "triangles")
    textures = os.path.join(scene, "Textures")
    old = scene_dir(os.path.join(levels, "Map1")) + "/Textures"
    for f in os.listdir(textures):                                  # Map3 a des textures du même nom, à la casse près
        os.remove(os.path.join(textures, f))
    for name in {nvr.material(m)[3] for m in mats if not nvr.material(m)[3].startswith("td_")}:
        real = next(f for f in os.listdir(old) if f.lower() == name)
        shutil.copy(os.path.join(old, real), os.path.join(textures, name))
    w = SPAN / TILES
    from concurrent.futures import ThreadPoolExecutor
    b.ground(16, 0, 0, 100)

    def paint(rc):
        r, c = rc
        replace(os.path.join(textures, f"td_ground_{r}{c}.dds"), dds(b.ground(TILE_PX, X0 + c * w, Z0 + r * w, w)))
    with ThreadPoolExecutor(4) as pool:
        list(pool.map(paint, [(r, c) for r in range(TILES) for c in range(TILES)]))
    style = b.plan["style"]
    replace(os.path.join(textures, "td_wild.dds"), dds(np.clip(b.tex(style["wild"])[:, :, :3] * style.get("wild_gain", .5) * style.get("gain", 1.5), 0, 255).astype(np.uint8)))
    replace(os.path.join(target, "sun.ini"), SUN.encode())
    path = os.path.join(target, "Constants.var")
    text = open(path, encoding="latin1", newline="").read()
    for key, value in (("ai_StartingGold", "650.000"), ("ai_AmbientGoldAmount", "0.000")):       # l'or vient des ennemis, pas du temps
        text, n = re.subn(rf"(?m)^({key}\s*=\s*)\S+", rf"\g<1>{value}", text)
        assert n == 1, key
    replace(path, text.encode("latin1"))
    rules_file(b, os.path.join(target, "TowerDefense.txt"))
    minimap(b.top(1400), os.path.join(target, "INFO"))
    for stem, (x, z) in b.plan["objects"].items():
        move_object(scene, stem, x, z)
    replace(os.path.join(target, "Light.dat"), b"")
    replace(os.path.join(target, "Particles.dat"), "".join(f"{name} {x:.1f} {y:.1f} {z:.1f} {rest}\r\n" for name, x, y, z, rest in b.effects()).encode())


def simplify(p, tolerance=8.0):
    """Moins de points pour le même tracé (Douglas-Peucker)."""
    d = p[-1] - p[0]
    off = np.abs((p[:, 0] - p[0, 0]) * d[1] - (p[:, 1] - p[0, 1]) * d[0]) / max(np.linalg.norm(d), 1e-6)
    if np.linalg.norm(d) < 1:
        off = np.linalg.norm(p - p[0], axis=1)
    k = int(off.argmax())
    if off[k] <= tolerance:
        return p[[0, -1]]
    return np.r_[simplify(p[:k + 1], tolerance)[:-1], simplify(p[k:], tolerance)]


def rules_file(b, path):
    """Ce que le serveur lit (TowerDefenseMap.cs) : chemins, départs, nexus et zones de pose."""
    o, cell = b.plan["objects"], 50
    n = int(SPAN / cell)
    zones = np.full((n, n), ".")
    at = ((np.arange(n) + .5) * cell / STEP).astype(int)
    play, dpath = b.play[np.ix_(at, at)], b.dpath[np.ix_(at, at)]
    free = play > 30
    for x, z, r in [(*o["HQ_T1"], 420), (*o["HQ_T2"], 420), (*o["OrderShop01"], 260), (*o["ChaosShop01"], 260)] + b.posts:
        gx, gz = np.meshgrid(X0 + (np.arange(n) + .5) * cell, Z0 + (np.arange(n) + .5) * cell)
        free &= np.hypot(gx - x, gz - z) > r
    zones[free] = "b"
    zones[dpath < 190] = "p"
    with open(path, "w") as f:
        for (pts, _), side in zip(b.paths, ("1", "2")):
            f.write("path|" + ";".join(f"{x:.0f},{z:.0f}" for x, z in simplify(np.r_[pts, [b.plan["paths"][int(side) - 1][-1]]])) + "\n")
            f.write("hero|%d,%d\nnexus|%d,%d\n" % (*o["__Spawn_T" + side], *o["HQ_T" + side]))
        f.write(f"zones|{X0:.0f},{Z0:.0f},{cell},{n},{n}\n")
        f.write("\n".join("".join(r) for r in zones) + "\n")
    print("points par chemin :", [len(simplify(p)) for p, _ in b.paths], "cases de pose :", int((zones == "b").sum()))


def minimap(img, folder):
    """La minicarte couvre la taille de niveau de Map3 (__LevelSize_)."""
    for name in ("2DLevelMiniMap.dds", "map_mini.dds"):
        path = os.path.join(folder, name)
        size = Image.open(path).size
        f = io.BytesIO()
        Image.fromarray(img).convert("RGBA").resize(size, Image.LANCZOS).save(f, "DDS")
        replace(path, f.getvalue())


if __name__ == "__main__":
    main()
