"""Lets the spells and items that only take a champion take the enemies of the tower defense mode too (Garen's R, Deathfire Grasp...).

    python3 targets.py <game folder> [<game folder> ...] [--list]

Run it on a COPY of the client and on the copy the server reads: both sides check what a spell may be cast on. Each changed file is
written anew and put in the old one's place, so that a copy made of hard links leaves the original alone. A second run changes nothing.
"""
import os
import pathlib
import re
import struct
import sys

ENEMIES, FRIENDS, NEUTRAL, MINIONS, HEROES = 0x400, 0x800, 0x4000, 0x8000, 0x10000
# Meant for enemies, though its flags name friends too: the wave that also speeds allies up.
ALSO = {"EzrealEssenceFluxMissile"}


def key(name):
    value = 0
    for letter in "spelldata*" + name.lower():
        value = (ord(letter) + 65599 * value) & 0xFFFFFFFF
    return value


# The segments of a version 2 .inibin before its strings: bit of the header, bytes per value (0: eight booleans a byte).
SEGMENTS = [4, 4, 1, 2, 1, 0, 3, 12, 2, 8, 4, 16]


class Inibin:
    def __init__(self, path):
        self.data = data = path.read_bytes()
        if data[0] != 2:
            raise ValueError(f"{path}: version {data[0]}")
        self.strings, self.kinds = struct.unpack_from("<HH", data, 1)
        at, self.whole = 5, {}
        for bit, size in enumerate(SEGMENTS):
            if not self.kinds >> bit & 1:
                continue
            count, = struct.unpack_from("<H", data, at)
            keys = struct.unpack_from(f"<{count}I", data, at + 2)
            at += 2 + 4 * count
            if bit == 0:
                self.whole = {name: at + 4 * index for index, name in enumerate(keys)}
            at += (count + 7) // 8 if size == 0 else count * size
        self.offsets = {}
        if self.kinds >> 12 & 1:
            count, = struct.unpack_from("<H", data, at)
            keys = struct.unpack_from(f"<{count}I", data, at + 2)
            at += 2 + 4 * count
            self.offsets = {name: at + 2 * index for index, name in enumerate(keys)}
            at += 2 * count
        self.start = len(data) - self.strings
        if at != self.start:
            raise ValueError(f"{path}: read to {at}, strings start at {self.start}")

    def text(self, name):
        if name not in self.offsets:
            return None
        begin = self.start + struct.unpack_from("<H", self.data, self.offsets[name])[0]
        return self.data[begin:self.data.index(b"\0", begin)].decode("latin-1")

    def number(self, name):
        if name in self.whole:
            return struct.unpack_from("<I", self.data, self.whole[name])[0]
        text = self.text(name)
        return int(text) if text and text.isdigit() else None

    def put(self, name, value):
        data = bytearray(self.data)
        if isinstance(value, int) and name in self.whole:
            struct.pack_into("<I", data, self.whole[name], value)
        else:
            # A string may serve several keys: the new one goes to the end.
            struct.pack_into("<H", data, self.offsets[name], self.strings)
            data += str(value).encode("latin-1") + b"\0"
            self.strings = len(data) - self.start
            struct.pack_into("<H", data, 1, self.strings)
        self.data = bytes(data)


def main():
    folders = [pathlib.Path(name) for name in sys.argv[1:] if name != "--list"]
    if not folders:
        sys.exit(__doc__)
    for folder in folders:
        changed = []
        for path in sorted((folder / "DATA/Spells").iterdir()):
            if path.suffix.lower() != ".inibin":
                continue
            name, spell = path.stem, Inibin(path)
            flags = spell.number(key("Flags")) or 0
            if not flags & ENEMIES or not flags & HEROES or flags & MINIONS or flags & FRIENDS and name not in ALSO:
                continue
            changed.append(name)
            if "--list" in sys.argv:
                continue
            spell.put(key("Flags"), flags | NEUTRAL | MINIONS)
            words = spell.text(key("TextFlags"))
            if words is not None:
                spell.put(key("TextFlags"), re.sub(r"\s*\|\s*AffectNeutral", "", words) + " | AffectNeutral | AffectMinions")
            new = path.with_suffix(".new")
            new.write_bytes(spell.data)
            os.replace(new, path)
        print(f"{folder}: {len(changed)} spells: {', '.join(changed)}")


main()
