"""Reads an inibin (version 2) into {key hash: value}; h() is the key hash of "Section*Name"."""
import struct, os


def h(s):
    x = 0
    for c in s.lower(): x = (ord(c) + 65599 * x) & 0xffffffff
    return x


def load(path):
    b = open(path, 'rb').read(); o = 5; out = {}
    flags, = struct.unpack_from('<H', b, 3)
    specs = [(0, '<i', 4), (1, '<f', 4), (2, 'B10', 1), (3, '<H', 2), (4, '<B', 1), (5, 'bool', 0), (6, '<3B', 3), (7, '<3f', 12),
             (8, '<2B', 2), (9, '<2f', 8), (10, '<4B', 4), (11, '<4f', 16), (12, 'str', 2)]
    for bit, t, size in specs:
        if not flags & (1 << bit): continue
        n, = struct.unpack_from('<H', b, o); o += 2
        keys = struct.unpack_from('<%dI' % n, b, o); o += 4 * n
        if t == 'bool':
            bits = b[o:o + (n + 7) // 8]; o += (n + 7) // 8
            for i, k in enumerate(keys): out[k] = bool(bits[i // 8] >> (i % 8) & 1)
        elif t == 'str':
            offsets = struct.unpack_from('<%dH' % n, b, o); o += 2 * n
            for k, at in zip(keys, offsets):
                out[k] = b[o + at:b.index(b'\0', o + at)].decode('latin-1')
        else:
            for k in keys:
                if t == 'B10': v = b[o] / 10
                else:
                    v = struct.unpack_from(t, b, o); v = v[0] if len(v) == 1 else v
                out[k] = v; o += size
    return out


def index(data_root):
    """Every spell inibin under DATA (DATA/Spells and DATA/Characters/<name>/Spells), by lower-case name."""
    found = {}
    for base, _, files in os.walk(data_root):
        low = base.lower().replace('\\', '/')
        if not (low.endswith('/spells') or '/spells/' in low): continue
        for f in files:
            if f.lower().endswith('.inibin'): found.setdefault(f[:-7].lower(), os.path.join(base, f))
    return found
