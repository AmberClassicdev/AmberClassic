"""python3 unite.py <dossier game d'une COPIE du client 1.0.0.150> : l'unité des joueurs à la place du champion.

Le client n'accepte qu'un champion par siège. Le mode charge donc SEAT et lui donne le modèle SKIN (Hero/PlayerUnit.cs, mêmes noms) ;
cet outil donne à ce siège le portrait, l'icône de minicarte, l'écran de chargement et le nom de l'unité, et retire les touches de la boutique et de la fiche de champion.
À relancer sans risque.
Aucun fichier n'est écrit sur place : la copie peut être faite de liens durs. La sortie vient du client : jamais dans le dépôt.
"""
import os
import pathlib
import re
import sys

from PIL import Image, ImageDraw

SEAT, SKIN = "Lux", "Blue_Minion_Wizard"
SQUARE, CIRCLE = "BlueRange_Square.dds", "BlueRange_Circle.dds"
PASSIVE = "LuxIlluminatingFraulein.dds"
# Les deux sorts d'invocateur que le client affiche au chargement : leurs cases restent vides.
SUMMONER = {"SummonerFlash": "Summoner_flash.dds", "SummonerDot": "SummonerIgnite.dds"}
# Ses quatre sorts : le serveur les laisse dans les cases, sans rang (Hero/PlayerUnit.cs). Icône noire et texte vide.
SPELLS = {"LuxLightBinding": "LuxCrashingBlitz2.dds", "LuxPrismaticWave": "LuxPrismaWrap.dds",
          "LuxLightStrikeKugel": "LuxLightStrikeKugel.dds", "LuxMaliceCannon": "LuxFinaleFunkeln.dds"}
NAME, TITLE = "Bâtisseur", "construit les tours"

root = pathlib.Path(sys.argv[1], "DATA")
if not pathlib.Path(sys.argv[1], "LEVELS", "Map3", "TowerDefense.txt").exists():
    sys.exit("Ce dossier n'est pas la copie du mode (LEVELS/Map3/TowerDefense.txt absent) : rien n'est écrit.")
seat, skin = root / "Characters" / SEAT, root / "Characters" / SKIN / "Info"


def replace(path, write):
    fresh = path.with_name(path.name + ".new")
    write(fresh)
    os.replace(fresh, path)


def picture(path, image):
    replace(path, lambda fresh: image.save(fresh, format="DDS"))


square = Image.open(skin / SQUARE).convert("RGBA")
for part, source in (("Square", SQUARE), ("Circle", CIRCLE)):
    replace(seat / "Info" / f"{SEAT}_{part}_0.dds", lambda fresh: fresh.write_bytes((skin / source).read_bytes()))
for icon in (seat / "Info" / PASSIVE, *(root / "Spells" / "Icons2D" / name for name in (SUMMONER | SPELLS).values())):
    picture(icon, Image.new("RGBA", (64, 64), (12, 14, 18, 255)))

loading = Image.new("RGB", (308, 560), (16, 22, 34))
ImageDraw.Draw(loading).rectangle((25, 151, 282, 408), outline=(120, 104, 62), width=2)
loading.paste(square.convert("RGB").resize((254, 254), Image.LANCZOS), (27, 153))
picture(seat / f"{SEAT}LoadScreen.dds", loading)

texts = {f"game_character_displayname_{SEAT}": NAME, f"game_character_displayname_{SKIN}": NAME,
         f"game_character_description_{SEAT}": TITLE, f"game_character_passiveName_{SEAT}": "", f"game_character_passiveDescription_{SEAT}": ""}
texts |= {f"game_character_{part}_{SEAT}": "" for part in ("lore", "tips", "opposing_tips", "friendlyTooltip", "enemyTooltip")}
texts |= {f"game_spell_{part}_{spell}": "" for spell in SUMMONER for part in ("displayname", "description", "tooltip")}
for spell in SPELLS:
    texts |= {f"game_spell_displayname_{spell}": "Vide", f"game_spell_description_{spell}": "Rien ici.",
              f"game_spell_tooltip_{spell}": "<titleLeft>Vide</titleLeft><titleRight></titleRight><mainText>Rien ici.</mainText>",
              f"game_spell_levelup_{spell}": "<postScriptTitle> </postScriptTitle>"}
for path in (root / "Menu").glob("fontconfig_*.txt"):
    lines = [line for line in path.read_bytes().decode("utf-8-sig").split("\n")
             if not ((found := re.match(r'tr "(\w+)"', line)) and found[1] in texts)]
    first = next(i for i, line in enumerate(lines) if line.startswith("tr "))
    lines[first:first] = [f'tr "{key}" = "{text}"\r' for key, text in texts.items()]
    replace(path, lambda fresh: fresh.write_bytes("\n".join(lines).encode("utf-8")))
keys = root / "CFG" / "defaults" / "Input.ini"
unbound = re.sub(rb"(?m)^(evtOpenShop|evtShowCharacterMenu)\s*=[^\r\n]*", rb"\1 = [<Unbound>]", keys.read_bytes())
replace(keys, lambda fresh: fresh.write_bytes(unbound))
print(f"{SEAT} porte le portrait et le nom de {SKIN}")
