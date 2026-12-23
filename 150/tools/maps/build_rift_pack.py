#!/usr/bin/env python3
"""Builds the autumn and winter rift pack of the 1.0.0.150 line (NOT RETAIL, owner's request of 22 December 2026).

usage: build_rift_pack.py <1.0.0.132 LEVELS> <1.0.0.150 LEVELS> <out.zip>

The 1.0.0.150 client ships no LEVELS/Map2 (Summoner's Rift, Autumn) nor LEVELS/Map6 (Winter); 1.0.0.132 does. Each folder of the pack is the
1.0.0.132 folder (scene, terrain, navigation grid, lights, minimap) with the rules of the 1.0.0.150 LEVELS/Map1 in it:
  - Scripts (LevelScript, CreateLevelProps, NeutralMinionSpawn), DeathTimes, ExpCurve, Items and Mission are Map1's files. The Scripts folder
    is Map1's whole: 1.0.0.132's Map6 also held a tutorial test (TestAdvancedTutorial.xml, Ai*.dat) that no map of the 150 has;
  - Constants.var is Map1's, but for the lines that belong to the scene: the map's own music, ambient sound and camera bounds.
Three things of the 1.0.0.132 scenes that the 1.0.0.150 client draws wrongly are mended (each seen in the client before and after):
  - Autumn's river. The 132 paints the water from AuxTextures and only masks it with LakeMask01; the 150 has one texture, LakeMask01 itself (colour and
    opacity), and scrolls it by the keys of Lake01.cfg. With the 132's files the grey mask is the water. Map1's mesh, texture and cfg (the same river) go in;
  - 32-bit textures without an alpha channel (X8R8G8B8, a zero fourth byte): the 150 takes that byte for the opacity, so Winter's nutcrackers, gifts,
    snowmen and hats (props_1 to props_4) were invisible. The byte becomes 255 and the header says A8R8G8B8;
  - Autumn's two cart wheels have no texture file in the 132 folder; Winter's own copy (the one without snow) goes in.
So the client and the server read, for both maps, the numbers of the 150's own Summoner's Rift. Riot's files are never committed: the zip goes to the
download host, and its size, SHA-256 and unpacked size into RiftScenePack.cs. The zip is the same for the same input (sorted entries, one date).
"""
import hashlib
import os
import re
import struct
import sys
import zipfile

VERSION = "2"  # RiftScenePack.Version
MAPS = ("Map2", "Map6")
RULES = ("DeathTimes.inibin", "ExpCurve.inibin", "Items.inibin", "Mission.inibin")
SCENE_KEYS = ("aud_FMODMusicCueID", "aud_FMODAmbientEvent", "cam_MaxX", "cam_MaxY")
# Autumn's water, from the 150's Map1.
WATER = ("Scene/Lake01.SCB", "Scene/CFG/Lake01.cfg", "Scene/Textures/LakeMask01.dds")
WHEEL = "Scene/Textures/Wheel01.dds"
# Exporter leftovers of the 1.0.0.132 folder: Python scripts the game never reads.
SKIPPED = (".py",)


def files(folder):
    """The folder's files by lower-case relative path: (relative path as spelt, full path)."""
    found = {}
    for root, _, names in os.walk(folder):
        for name in names:
            path = os.path.join(root, name)
            relative = os.path.relpath(path, folder).replace(os.sep, "/")
            assert relative.lower() not in found, relative
            found[relative.lower()] = (relative, path)
    return found


def constants(rules, scene):
    """Map1's Constants.var with the scene's own value for each of SCENE_KEYS."""
    def line(text, key):
        found = re.findall(rb"(?m)^" + key.encode() + rb"[ \t]*=[^\r\n]*", text)
        assert len(found) == 1, (key, len(found))
        return found[0]
    for key in SCENE_KEYS:
        rules = rules.replace(line(rules, key), line(scene, key))
    return rules


def read(path):
    with open(path, "rb") as file:
        return file.read()


def opaque(data):
    """A 32-bit DDS without an alpha channel as the same picture with a full one; any other file as it is."""
    if data[:4] != b"DDS " or struct.unpack_from("<I", data, 80)[0] != 0x40 or struct.unpack_from("<I", data, 88)[0] != 32:
        return data
    height, width = struct.unpack_from("<2I", data, 12)
    assert len(data) == 128 + width * height * 4 and not any(data[131::4]), "one level, an empty fourth byte"
    mended = bytearray(data)
    struct.pack_into("<I", mended, 80, 0x41)  # DDPF_RGB | DDPF_ALPHAPIXELS
    struct.pack_into("<I", mended, 104, 0xFF000000)
    mended[131::4] = b"\xff" * (width * height)
    return bytes(mended)


def main(old, new, out):
    rift = files(os.path.join(new, "Map1"))
    unpacked = 0
    with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as pack:
        for name in MAPS:
            scene = files(os.path.join(old, name))
            entries = {key: (relative, read(path)) for key, (relative, path) in scene.items()
                       if not key.endswith(SKIPPED) and not key.startswith("scripts/")}
            for key, (relative, path) in rift.items():
                if key.startswith("scripts/") or key in [rule.lower() for rule in RULES]:
                    entries[key] = (relative, read(path))
            entries["constants.var"] = (entries["constants.var"][0], constants(read(rift["constants.var"][1]), entries["constants.var"][1]))
            if name == "Map2":
                for path in WATER:
                    assert path.lower() in entries, path
                    entries[path.lower()] = (entries[path.lower()][0], read(rift[path.lower()][1]))
                assert WHEEL.lower() not in entries
                entries[WHEEL.lower()] = (WHEEL, read(files(os.path.join(old, "Map6"))[WHEEL.lower()][1]))
            entries = {key: (relative, opaque(data)) for key, (relative, data) in entries.items()}
            entries["amber-rift.txt"] = ("amber-rift.txt", VERSION.encode())
            for key in sorted(entries):
                relative, data = entries[key]
                info = zipfile.ZipInfo(f"LEVELS/{name}/{relative}", (2012, 10, 25, 0, 0, 0))
                info.compress_type = zipfile.ZIP_DEFLATED
                pack.writestr(info, data)
                unpacked += len(data)
            print(name, len(entries), "files")
    digest = hashlib.sha256()
    with open(out, "rb") as file:
        for block in iter(lambda: file.read(1 << 20), b""):
            digest.update(block)
    print("Size", os.path.getsize(out), "Sha256", digest.hexdigest().upper(), "Unpacked", unpacked)


if __name__ == "__main__":
    if len(sys.argv) != 4:
        sys.exit(__doc__)
    main(*sys.argv[1:])
