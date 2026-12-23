"""python3 shop_range.py <League of Legends.exe of a COPY of the 1.0.0.150 client>: the shop opens wherever the champion stands.

The client itself refuses to shop further than 1250 from a shop of the champion's team (0x984A70, the squared distance at 0xBBBA24, read
nowhere else). This writes a distance no map reaches in its place, four bytes in all. The server has its own answer (ShopService.OpenEverywhere).
A second run changes nothing. Never for the client people play the real game with.
"""
import os
import pathlib
import struct
import sys

ADDRESS = 0xBBBA24
STOCK, WIDE = struct.pack("<f", 1250.0 ** 2), struct.pack("<f", 1e12)


def offset(image, address):
    """Where a virtual address is in the file, from the section table."""
    pe = struct.unpack_from("<I", image, 0x3C)[0]
    count, optional = struct.unpack_from("<H", image, pe + 6)[0], struct.unpack_from("<H", image, pe + 20)[0]
    base = struct.unpack_from("<I", image, pe + 24 + 28)[0]
    for index in range(count):
        _, start, size, raw = struct.unpack_from("<4I", image, pe + 24 + optional + 40 * index + 8)
        if start <= address - base < start + size:
            return raw + address - base - start
    sys.exit("not the 1.0.0.150 client")


path = pathlib.Path(sys.argv[1])
image = bytearray(path.read_bytes())
at = offset(image, ADDRESS)
if image[at:at + 4] == WIDE:
    sys.exit("already done")
if image[at:at + 4] != STOCK or image.count(struct.pack("<I", ADDRESS)) != 1:
    sys.exit("not the 1.0.0.150 client")
image[at:at + 4] = WIDE
# A new file in place of the old one: the copy may be made of hard links.
fresh = path.with_name(path.name + ".new")
fresh.write_bytes(image)
fresh.chmod(path.stat().st_mode)
os.replace(fresh, path)
print(f"{path}: shop distance 1250 -> 1000000")
