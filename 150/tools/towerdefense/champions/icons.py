"""python3 icons.py <folder of a COPY of the 1.0.0.150 client>: item and spell icons the card panel can draw.

The panel's film draws no DDS that holds mipmaps; 57 item icons and 313 spell icons do. This keeps their first, full size level only, the form
the other icons have. The game's own screens draw them the same. A second run changes nothing.
"""
import os
import pathlib
import struct
import sys

BLOCK = {b"DXT1": 8, b"DXT3": 16, b"DXT5": 16}
changed = left = 0
for path in sorted(path for kind in ("Items", "Spells") for path in pathlib.Path(sys.argv[1], "DATA", kind, "Icons2D").iterdir()):
    if path.suffix.lower() != ".dds":
        continue
    data = path.read_bytes()
    if data[:4] != b"DDS " or struct.unpack_from("<I", data, 28)[0] <= 1:
        continue
    if data[84:88] not in BLOCK:
        print("left as it is:", path.name)
        left += 1
        continue
    height, width = struct.unpack_from("<2I", data, 12)
    header = bytearray(data[:128])
    struct.pack_into("<I", header, 8, struct.unpack_from("<I", header, 8)[0] & ~0x20000)
    struct.pack_into("<I", header, 28, 0)
    struct.pack_into("<I", header, 108, 0x1000)
    # A new file in place of the old one: the copy may be made of hard links.
    fresh = path.with_name(path.name + ".new")
    fresh.write_bytes(header + data[128:128 + ((width + 3) // 4) * ((height + 3) // 4) * BLOCK[data[84:88]]])
    os.replace(fresh, path)
    changed += 1
print(f"{changed} icons changed, {left} left")
