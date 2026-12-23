"""Plans des cartes. La moitié gauche est dessinée, la droite est son reflet autour de MID."""
MID = 6477
TREES = [27, 36, 30, 9, 31, 20, 25, 15, 37, 41]


def mirror(points):
    return [(2 * MID - x, z) for x, z in points]


def both(points):
    return [points, mirror(points)]


# Objets de Map3 que ce mode n'emploie pas, rangés dans le coin fermé en bas de la carte.
UNUSED = ["Turret_T1_C_07", "Turret_T1_C_08", "Turret_T1_C_09", "Turret_T1_C_010", "Turret_T2_L_01", "Turret_T2_L_02", "Turret_T2_L_03", "Turret_T2_L_04",
          "Turret_OrderTurretShrine", "Turret_ChaosTurretShrine", "Barracks_T1_C1", "Barracks_T2_C1", "LevelProp_ShopMale", "LevelProp_ShopMale1",
          "LevelProp_Teemo", "LevelProp_Tryndamere"]
RELICS = ["Info_HealthPack01", "Info_HealthPack02", "Info_HealthPack03", "Info_HealthPack04"]      # soins de l'ARAM


def objects(nexus, spawn, shop):
    o = {stem: (600 + 700 * i, 450) for i, stem in enumerate(UNUSED)}
    o.update({stem: (600 + 700 * i, 12300) for i, stem in enumerate(RELICS)})
    for (left, right), (x, z) in ((("HQ_T1", "HQ_T2"), nexus), (("__Spawn_T1", "__Spawn_T2"), spawn), (("OrderShop01", "ChaosShop01"), shop)):
        o[left], o[right] = (x, z), (2 * MID - x, z)
    return o


GREEN = dict(grass="Map3/tutorial_grass_ground_blend2.dds", grass2="Map1/grass_tx_cm.dds", dirt="Map1/order_dirt.dds", dirt_gain=.8,
             road="Map1/order_tile_floor.dds", road_gain=1.1, wild="Map1/order_ground_mix2.dds", wild_gain=.6)



def sided(props):
    """Objets de la moitié gauche et leurs vis-à-vis : (numéro, x, z, angle)."""
    return props + [(n, 2 * MID - x, z, 180 - a) for n, x, z, a in props]


def spiral(cx, cz, turns, step=24):
    """Chemin en spirale vers un centre, à partir du nord ; turns = [(tour, rayon en x, rayon en z)...]."""
    from math import cos, radians, sin
    out, a = [], 0
    while a <= turns[-1][0] * 360:
        k = next(i for i in range(len(turns) - 1) if a <= turns[i + 1][0] * 360)
        (t1, x1, z1), (t2, x2, z2) = turns[k], turns[k + 1]
        f = (a / 360 - t1) / (t2 - t1)
        out.append((cx + (x1 + (x2 - x1) * f) * cos(radians(90 + a)), cz + (z1 + (z2 - z1) * f) * sin(radians(90 + a))))
        a += step
    return out


CX, CZ = 3300, 6450
PLANS = {
    # Deux vallées séparées par un bois, un long lacet chacune (une voie par joueur, façon Element TD).
    "vallees": dict(
        paths=both([(3300, 10400), (3300, 9450), (1650, 9250), (1450, 8000), (2900, 7750), (4900, 8250), (5050, 6750), (3300, 6450), (1500, 6550), (1450, 5050),
                    (3200, 5150), (5000, 5250), (5000, 3800), (3250, 3750), (3250, 2850)]),
        areas=[(900, 3050, 5700, 9950, 600), (2 * MID - 5700, 3050, 2 * MID - 900, 9950, 600), (5500, 5700, 2 * MID - 5500, 6500, 100)],
        groves=TREES, style=GREEN, seed=2, objects=objects((3250, 2550), (3300, 7100), (4300, 3050)),
        props=sided([(621, 2650, 10350, 0), (40, 3950, 10350, 180), (30, 480, 8700, 40), (18, 520, 6000, 0), (577, 5950, 4300, 200), (164, 5950, 7500, 0)])),
    # Deux clairières rondes : le chemin tourne deux fois autour du nexus, au centre (façon Green Circle TD).
    "cercles": dict(
        paths=both([(3300, 10500)] + spiral(CX, CZ, [(0, 2450, 2800), (.7, 2350, 2700), (1.1, 1400, 1550), (1.75, 1250, 1400), (2.0, 520, 560)])),
        areas=[(CX - 2800, CZ - 3200, CX + 2800, CZ + 3200, 2300), (2 * MID - CX - 2800, CZ - 3200, 2 * MID - CX + 2800, CZ + 3200, 2300), (5800, 6000, 2 * MID - 5800, 6900, 100)],
        groves=TREES, style=GREEN, seed=4, objects=objects((CX, CZ), (CX - 600, CZ + 650), (CX - 650, CZ - 550)),
        props=sided([(621, 2700, 10350, 0), (40, 3950, 10350, 180), (30, 480, 8900, 40), (577, 5900, 3550, 200), (18, 750, 3900, 0), (164, 5750, 6900, 0)])),
    # Le chemin se recoupe deux fois ; les deux voies longent la place du milieu, partagée en coop (façon Wintermaul).
    "carrefour": dict(
        paths=both([(1500, 10400), (1500, 8350), (5450, 8350), (5450, 9550), (3500, 9550), (3500, 5250), (5450, 5250), (5450, 6750), (1500, 6750), (1500, 3850), (3500, 3850)]),
        areas=[(850, 3150, 2 * MID - 850, 9950, 700)],
        islands=[(MID, 9700, 520), (MID, 3350, 520)],
        groves=TREES, style=GREEN, seed=6, objects=objects((3900, 3850), (4500, 7550), (4600, 3700)),
        props=sided([(621, 880, 10350, 0), (40, 2150, 10350, 180), (30, 430, 7600, 40), (18, 430, 5300, 0), (577, 2700, 2700, 200)]) + [(164, MID, 3350, 0)]),
}
