"""
Ajoute au client 1.0.0.150 (une COPIE) les sorts, icônes et textes du menu des tours, à partir de towers.json.
Aucun fichier d'origine n'est écrit sur place : la copie de travail peut être faite de liens durs.

    python3 pack.py <dossier game de la copie>

La copie se reconnaît à la carte du mode (LEVELS/Map3/TowerDefense.txt) : sans elle, rien n'est écrit. Le serveur doit lire les mêmes données
que le client (GAME_DATA_ROOT), car il ne nomme au client que les sorts qu'il y trouve.
"""
import json
import os
import re
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "spellkb"))
import inibin  # noqa: E402

TOWERS = os.path.join(HERE, "..", "..", "src", "Amberline", "Simulation", "Maps", "TowerDefense", "Towers", "towers.json")
FUSIONS = os.path.join(os.path.dirname(TOWERS), "fusions.json")
# Comme TowerFusion.Cost et TowersModule.FusionGap (serveur).
FUSION_COST = 3


# La tour se pose n'importe où sur la carte.
PLACE_REACH = 25000
# Cercle sous le curseur d'une tour qui touche toute la carte : sa place au sol, pas sa portée.
GLOBAL_RING = 100


def key(name):
    return inibin.h("SpellData*" + name)


def write_inibin(values):
    """Version 2 : les entiers et les booléens gardent leur section, le reste est écrit en texte, comme beaucoup de fiches du client."""
    ints = {k: v for k, v in values.items() if type(v) is int}
    bools = {k: v for k, v in values.items() if type(v) is bool}
    texts = {k: v if isinstance(v, str) else "%g" % v for k, v in values.items() if type(v) not in (int, bool)}
    blob, at = bytearray(), {}
    for text in texts.values():
        if text not in at:
            at[text] = len(blob)
            blob += text.encode("latin-1") + b"\0"
    flags = (1 if ints else 0) | (32 if bools else 0) | 4096
    out = bytearray(struct.pack("<BHH", 2, len(blob), flags))
    if ints:
        out += struct.pack("<H%dI" % len(ints), len(ints), *ints) + struct.pack("<%di" % len(ints), *ints.values())
    if bools:
        bits = bytearray((len(bools) + 7) // 8)
        for i, v in enumerate(bools.values()):
            bits[i // 8] |= v << (i % 8)
        out += struct.pack("<H%dI" % len(bools), len(bools), *bools) + bits
    out += struct.pack("<H%dI" % len(texts), len(texts), *texts) + struct.pack("<%dH" % len(texts), *(at[t] for t in texts.values()))
    return bytes(out + blob)


def replace(path, data):
    """Remplace un fichier sans écrire dans l'ancien (lien dur)."""
    if os.path.exists(path):
        os.remove(path)
    with open(path, "wb") as f:
        f.write(data)


def fr(value):
    """Un nombre comme on l'écrit en français, sans zéros inutiles."""
    return ("%.2f" % value).rstrip("0").rstrip(".").replace(".", ",")


def percent(value):
    return fr(value * 100) + " %"


# Une ligne de texte par chiffre des tours : (dans une amélioration, dans la fiche de la tour).
# Les chiffres qui vont par deux (durée, fréquence, part) sont écrits avec leur premier.
LINES = {
    "damage": (lambda v: "+%s de dégâts" % percent(v), lambda v: "Dégâts : %s" % fr(v)),
    "speed": (lambda v: "+%s de cadence" % percent(v), lambda v: "Cadence : %s par seconde" % fr(v)),
    "range": (lambda v: "+%s de portée" % fr(v), lambda v: "Portée : %s" % fr(v)),
    "splash": (lambda v: "+%s de rayon d'explosion" % fr(v), lambda v: "Explosion : rayon de %s" % fr(v)),
    "splashShare": (lambda v: "+%s de dégâts autour de la cible" % percent(v), lambda v: "Autour de la cible : %s des dégâts" % percent(v)),
    "targets": (lambda v: "Touche %s cible%s de plus, à 50 %% des dégâts" % (fr(v), "s" if v > 1 else ""),) * 2,
    "slow": (lambda v: "+%s de ralentissement" % percent(v), lambda v: "Ralentit de %s" % percent(v)),
    "slowTime": (lambda v: "+%s s de ralentissement" % fr(v), lambda v: "Durée du ralentissement : %s s" % fr(v)),
    "burn": (lambda v: "Brûlure par seconde : +%s des dégâts" % percent(v),) * 2,
    "burnTime": (lambda v: "Brûlure : +%s s" % fr(v), lambda v: "Durée de la brûlure : %s s" % fr(v)),
    "stun": (lambda v: "Étourdissement : +%s s" % fr(v), lambda v: "Étourdit %s s" % fr(v)),
    "stunEvery": (lambda v: "Étourdit toutes les %s attaques" % fr(v),) * 2,
    "push": (lambda v: "Recul : +%s" % fr(v), lambda v: "Renvoie de %s en arrière" % fr(v)),
    "pushEvery": (lambda v: "Renvoie toutes les %s attaques" % fr(v),) * 2,
    "critical": (lambda v: "+%s de chances de coup critique" % percent(v),) * 2,
    "criticalDamage": (lambda v: "+%s de dégâts critiques" % percent(v),) * 2,
    "shred": (lambda v: "Retire %s de l'armure et de la résistance magique" % percent(v),) * 2,
    "weaken": (lambda v: "La cible subit +%s de dégâts des tours" % percent(v),) * 2,
    "percent": (lambda v: "+%s de la vie maximale de la cible (5 fois moins sur un boss)" % percent(v),) * 2,
    "execute": (lambda v: "Achève sous %s de vie, sauf les boss" % percent(v),) * 2,
    "auraDamage": (lambda v: "Tours proches : +%s de dégâts" % percent(v),) * 2,
    "auraSpeed": (lambda v: "Tours proches : +%s de cadence" % percent(v),) * 2,
    "auraRange": (lambda v: "+%s de rayon de renfort" % fr(v), lambda v: "Rayon de renfort : %s" % fr(v)),
    "auraDetect": (lambda v: "Les tours proches révèlent aussi les invisibles à leur portée",) * 2,
    "income": (lambda v: "+%s or à la fin de chaque vague" % fr(v),) * 2,
    "bounty": (lambda v: "+%s or par ennemi tué par cette tour" % fr(v),) * 2,
    "trapEvery": (lambda v: "Pose un piège toutes les %s s" % fr(v),) * 2,
    "trapDamage": (lambda v: "Piège : +%s des dégâts de la tour" % percent(v), lambda v: "Piège : %s des dégâts de la tour" % percent(v)),
    "trapSplash": (lambda v: "Piège : +%s de rayon" % fr(v), lambda v: "Piège : rayon de %s" % fr(v)),
    "trapSlow": (lambda v: "Piège : ralentit de %s pendant 3 s" % percent(v),) * 2,
    "trapStun": (lambda v: "Piège : +%s s d'étourdissement" % fr(v),) * 2,
    "pets": (lambda v: "+%s petite%s tourelle%s" % (fr(v), *(("s", "s") if v > 1 else ("", ""))),) * 2,
    "petDamage": (lambda v: "Petites tourelles : +%s des dégâts de la tour" % percent(v), lambda v: "Petites tourelles : %s des dégâts de la tour" % percent(v)),
    "detect": (lambda v: "Révèle les invisibles à portée, pour toutes les tours",) * 2,
    "wholeMap": (lambda v: "Tire sur toute la carte",) * 2,
    "scorch": (lambda v: "Tous les ennemis à portée brûlent : %s des dégâts par seconde" % percent(v),) * 2,
    "petCarry": (lambda v: "Les petites tourelles portent aussi ses effets (ralentir, brûler, étourdir, repousser, affaiblir)",) * 2,
    "trapBounty": (lambda v: "+%s or par ennemi tué par un piège" % fr(v),) * 2,
    "trapBurn": (lambda v: "Piège : brûle 4 s, %s des dégâts de la tour par seconde" % percent(v),) * 2,
    "killBlast": (lambda v: "Les ennemis tués explosent : %s de leur vie maximale autour d'eux" % percent(v),) * 2,
}

FIELD_LINES = {
    "damage": lambda v: "Puissance : %s" % fr(v),
    "speed": None,
    "slow": lambda v: "Ralentit de %s" % percent(v),
    "weaken": lambda v: "Les ennemis subissent +%s de dégâts des tours" % percent(v),
}
PULSE_LINES = {"stunEvery": lambda v: "Étourdit toutes les %s vagues de froid" % fr(v)}

ULTIMATE_TARGETS = {
    "first": "Frappe l'ennemi le plus avancé",
    "strongest": "Frappe l'ennemi qui a le plus de vie",
    "zone": "Frappe les ennemis autour de la tour",
    "all": "Frappe tous les ennemis de la carte",
    "self": "",
    "gold": "",
}

AIMS = {
    "First": ("Premier", "l'ennemi le plus avancé", "Bowmaster_ArchersMark.dds"),
    "Last": ("Dernier", "l'ennemi le moins avancé", "Teemo_EagleEye.dds"),
    "Strongest": ("Plus résistant", "l'ennemi qui a le plus de vie", "Bowmaster_BullsEye.dds"),
    "Nearest": ("Plus proche", "l'ennemi le plus près de la tour", "Teemo_Sharpshooter.dds"),
}


def upgrade_text(changes):
    """Le bonus d'une fusion : les dégâts et la cadence y sont une part de ceux de la tour."""
    return "<br>".join(LINES[k][0](v) for k, v in changes.items())


def level_text(changes):
    """Un palier de branche : les dégâts s'ajoutent, la cadence est une part de celle de départ."""
    lines = {"damage": lambda v: "+%s dégâts" % fr(v), "speed": lambda v: "+%s de la cadence de départ" % percent(v)}
    return "<br>".join(lines.get(k, LINES[k][0])(v) for k, v in changes.items())


def fusion_cost(first, second):
    return (first["cost"] + second["cost"]) * FUSION_COST // 50 * 50


def fusion_text(first, second, bonus):
    return ("%s et %s deviennent une seule tour, plus grande. Elle garde les branches, les attaques et les deux ultimes.<br><br>%s"
            % (first["title"], second["title"] if first is not second else "sa jumelle", upgrade_text(bonus)))


def tower_text(tower):
    lines = [tower["text"], ""]
    special = FIELD_LINES if tower["mode"] == "field" else PULSE_LINES if tower["mode"] == "pulse" else {}
    for k, v in tower["stats"].items():
        if k == "range" and tower["mode"] == "global":
            continue
        line = special.get(k, LINES[k][1])
        if line:
            lines.append(line(v))
    lines.append("Dégâts %s" % ("magiques" if tower["type"] == "magic" else "physiques"))
    if tower.get("ground"):
        lines.append("Ne touche pas les ennemis volants")
    lines += ["", "Branches : " + ", ".join(b["name"] for b in tower["branches"])]
    return "<br>".join(lines)


def ultimate_text(tower):
    u, lines = tower["ultimate"], []
    if ULTIMATE_TARGETS[u["target"]]:
        lines.append(ULTIMATE_TARGETS[u["target"]] + (" et ceux à moins de %s de lui" % fr(u["radius"])
                     if u["target"] in ("first", "strongest") and u.get("radius") else " (rayon de %s)" % fr(u["radius"]) if u["target"] == "zone" else ""))
    if u.get("damage"):
        lines.append("Dégâts : %s fois ceux de la tour" % fr(u["damage"]))
    if u.get("stun"):
        lines.append("Étourdit %s s" % fr(u["stun"]))
    if u.get("slow"):
        lines.append("Ralentit de %s pendant %s s" % (percent(u["slow"]), fr(u["slowTime"])))
    if u.get("burn"):
        lines.append("Brûlure : %s des dégâts par seconde pendant %s s" % (percent(u["burn"]), fr(u["burnTime"])))
    if u.get("push"):
        lines.append("Renvoie de %s en arrière, sauf les boss" % fr(u["push"]))
    if u.get("haste"):
        lines.append("+%s de cadence pour la tour et ses tourelles pendant %s s" % (percent(u["haste"]), fr(u["hasteTime"])))
    if u.get("gold"):
        lines.append("Donne %s or" % fr(u["gold"]))
    lines.append("Recharge : %s s" % fr(u["cooldown"]))
    return "<br>".join(lines)


class Pack:
    def __init__(self, game):
        if not os.path.isfile(os.path.join(game, "LEVELS", "Map3", "TowerDefense.txt")):
            raise SystemExit("%s n'est pas une copie faite pour ce mode (pas de LEVELS/Map3/TowerDefense.txt) : rien n'est écrit" % game)
        self.data = os.path.join(game, "DATA")
        self.spells = os.path.join(self.data, "Spells")
        self.names, self.texts = [], {}
        # Le lancer de Gragas montre un cercle de rayon CastRadius sous le curseur ; Célérité est un bouton immédiat.
        self.bases = {n: inibin.load(os.path.join(self.spells, n + ".inibin")) for n in ("GragasBarrelRoll", "SummonerHaste")}
        self.icons = {}
        for base in (os.path.join(self.spells, "Icons2D"), os.path.join(self.data, "Items", "Icons2D")):
            for f in os.listdir(base):
                self.icons.setdefault(f.lower(), os.path.join(base, f))
        chars = os.path.join(self.data, "Characters")
        for c in os.listdir(chars):
            for info in ("Info", "info"):
                folder = os.path.join(chars, c, info)
                if os.path.isdir(folder):
                    for f in os.listdir(folder):
                        self.icons.setdefault(c.lower() + "/" + f.lower(), os.path.join(folder, f))

    def icon(self, name, source):
        real = self.icons.get(source.lower())
        if real is None:
            raise SystemExit("icône introuvable pour %s : %s" % (name, source))
        with open(real, "rb") as f:
            replace(os.path.join(self.spells, "Icons2D", name + ".dds"), f.read())
        return name + ".dds"

    def spell(self, name, icon, title, right, body, place=None):
        """place = rayon montré autour du curseur pour une pose au sol ; None = bouton immédiat."""
        v = dict(self.bases["SummonerHaste" if place is None else "GragasBarrelRoll"])
        v[key("InventoryIcon")] = self.icon(name, icon)
        for i in [""] + list("123456"):
            v[key("Cooldown" + i)] = v[key("ManaCost" + i)] = "0"
        # On construit aussi pendant que le champion est mort.
        v[key("IsDisabledWhileDead")] = False
        v[key("DisplayName")] = "game_spell_displayname_" + name
        v[key("Description")] = "game_spell_description_" + name
        v[key("DynamicTooltip")] = "game_spell_tooltip_" + name
        v[key("DynamicExtended")] = "game_spell_levelup_" + name
        if place is not None:
            v[key("CastRadius")] = "%g" % place
            v[key("CastRange")] = v[key("CastRangeDisplayOverride")] = "%d" % PLACE_REACH
        replace(os.path.join(self.spells, name + ".inibin"), write_inibin(v))
        tip = "<titleLeft>%s</titleLeft><titleRight>%s</titleRight><mainText>%s</mainText>" % (title, right, body)
        # Tant que le champion a un point de sort à placer, le client ajoute le texte "levelup" à l'infobulle, et la vide s'il n'a pas de balise.
        for kind, text in (("displayname", title), ("description", title), ("tooltip", tip), ("levelup", "<postScriptTitle> </postScriptTitle>")):
            self.texts["game_spell_%s_%s" % (kind, name)] = text
        self.names.append(name)

    def finish(self):
        path = os.path.join(self.spells, "ini.filelist")
        with open(path, "rb") as f:
            listed = [n for n in f.read().split(b"\0") if n]
        listed = [n for n in listed if not n.startswith(b"TDTower")] + [(n + ".ini").encode() for n in self.names]
        replace(path, b"\0".join(listed) + b"\0")
        menu = os.path.join(self.data, "Menu")
        for f in os.listdir(menu):
            if not (f.startswith("fontconfig_") and f.endswith(".txt")):
                continue
            with open(os.path.join(menu, f), encoding="utf-8-sig", newline="") as h:
                lines = [l for l in h.read().split("\n") if not re.match(r'tr "game_spell_\w+_TDTower', l)]
            first = next(i for i, l in enumerate(lines) if l.startswith("tr "))
            lines[first:first] = ['tr "%s" = "%s"\r' % (k, t.replace('"', "'")) for k, t in self.texts.items()]
            replace(os.path.join(menu, f), "\n".join(lines).encode("utf-8"))


def add_towers(pack, towers):
    """Les noms des sorts sont ceux de TowerMenus.Name (serveur)."""
    for t in towers:
        place = GLOBAL_RING if t["mode"] == "global" else t["stats"]["range"]
        pack.spell("TDTowerBuild" + t["id"], t["icon"], t["title"], "%d or" % t["cost"], tower_text(t), place)
        pack.spell("TDTowerOffer" + t["id"], t["icon"], t["title"], "%d or" % t["cost"], "Appuie pour prendre cette tour dans la partie.<br><br>" + tower_text(t))
        pack.spell("TDTowerTaken" + t["id"], "Summoner_promote.dds", t["title"] + " : prise", "", "Appuie pour la rendre.")
        u = t["ultimate"]
        pack.spell("TDTowerUlti" + t["id"], u["icon"], u["name"], "Ultime", ultimate_text(t))
        pack.spell("TDTowerNoUlti" + t["id"], u["icon"], u["name"], "Pas encore disponible",
                   "Il faut une branche au dernier palier.<br><br>" + ultimate_text(t))
        for b, branch in enumerate(t["branches"]):
            for level, (name, cost, changes) in enumerate(branch["levels"]):
                body = "%s, palier %d sur %d<br><br>%s" % (branch["name"], level + 1, len(branch["levels"]), level_text(changes))
                if level == 2:
                    body += "<br><br>Ferme le palier 3 des deux autres branches."
                pack.spell("TDTowerUp%s%d%d" % (t["id"], b, level), branch["icon"], name, "%d or" % cost, body)
    for aim, (name, who, icon) in AIMS.items():
        pack.spell("TDTowerAim" + aim, icon, "Vise : " + name.lower(), "", "Cette tour vise %s.<br><br>Appuie pour changer." % who)
    pack.spell("TDTowerSell", "Cardmaster_gold.dds", "Vendre", "",
               "Rend 75 % de l'or dépensé, ou tout si la tour n'a pas encore attaqué.<br><br>Le montant est affiché à droite de l'écran.")
    pack.spell("TDTowerFull", "Summoner_promote.dds", "Branche au maximum", "", "Il n'y a plus de palier à acheter ici.")
    pack.spell("TDTowerClosed", "FallenAngel_BlackShield.dds", "Branche fermée", "",
               "Une seule branche va au dernier palier. Une deuxième s'arrête au palier 2, la troisième reste fermée.")
    pack.spell("TDTowerNoFuse", "Summoner_revive.dds", "Fusionner", "",
               "Il faut deux tours côte à côte, chacune avec une branche au dernier palier. Toutes les tours se combinent entre elles, "
               "et chaque paire donne une tour différente.<br><br>Une tour fusionnée ne fusionne plus.")
    pack.spell("TDTowerNone", "FallenAngel_BlackShield.dds", "Vide", "", "Rien ici.")


def add_fusions(pack, towers, fusions):
    kinds = {t["id"]: t for t in towers}
    for first, second, name, bonus, *_ in fusions:
        a, b = kinds[first], kinds[second]
        pack.spell("TDTowerFuse" + first + second, b["icon"], name, "%d or" % fusion_cost(a, b), fusion_text(a, b, bonus))


if __name__ == "__main__":
    pack = Pack(sys.argv[1])
    with open(TOWERS, encoding="utf-8") as f:
        towers = json.load(f)["towers"]
    with open(FUSIONS, encoding="utf-8") as f:
        fusions = json.load(f)["fusions"]
    add_towers(pack, towers)
    add_fusions(pack, towers, fusions)
    pack.finish()
    print(len(pack.names), "sorts")
