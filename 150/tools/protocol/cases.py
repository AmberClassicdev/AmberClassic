"""cases.py exe sub limit indexVA tableVA defaultVA out.json
For each opcode, the handler VA and a fingerprint of the first ~40 instructions:
strings referenced, call targets, immediates."""
import sys, struct, json, re, pefile, capstone
path = sys.argv[1]
sub, limit, idx, tab, dflt = (int(x, 16) for x in sys.argv[2:7])
out = sys.argv[7]
pe = pefile.PE(path, fast_load=True)
base = pe.OPTIONAL_HEADER.ImageBase
img = pe.get_memory_mapped_image()
md = capstone.Cs(capstone.CS_ARCH_X86, capstone.CS_MODE_32)


def u32(va):
    return struct.unpack_from('<I', img, va - base)[0]


def cstr(va):
    o = va - base
    if not (0 <= o < len(img)):
        return None
    e = img.find(b'\0', o, o + 200)
    s = img[o:e]
    if len(s) >= 4 and all(32 <= c < 127 or c in (9, 10) for c in s):
        return s.decode()
    return None


def fingerprint(va, n=60):
    strings, calls, imms = [], [], []
    o = va - base
    count = 0
    for i in md.disasm(img[o:o + 1200], va):
        count += 1
        if i.mnemonic == 'call':
            try:
                calls.append(int(i.op_str, 16))
            except ValueError:
                calls.append(i.op_str)
        for h in re.findall(r'0x[0-9a-f]+', i.op_str):
            v = int(h, 16)
            s = cstr(v)
            if s:
                strings.append(s)
            elif i.mnemonic in ('push', 'mov', 'cmp') and v < 0x10000:
                imms.append(v)
        if i.mnemonic in ('ret', 'jmp') and count > 3 or count >= n:
            if i.mnemonic == 'jmp':
                break
            if i.mnemonic == 'ret' or count >= n:
                break
    return dict(strings=strings, calls=calls, imms=imms, n=count)


res = {}
for k in range(limit + 1):
    op = k + sub
    h = u32(tab + 4 * img[idx - base + k])
    if h == dflt:
        continue
    res[op] = dict(handler=h, **fingerprint(h))
json.dump(res, open(out, 'w'), indent=0, default=str)
print(len(res), 'opcodes with a handler')
