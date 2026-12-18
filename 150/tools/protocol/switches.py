"""Find large byte-opcode switch statements (jump tables) in a 32-bit PE."""
import sys, re, struct, pefile, capstone

path = sys.argv[1]
minimum = int(sys.argv[2], 0) if len(sys.argv) > 2 else 0xC0
pe = pefile.PE(path, fast_load=True)
base = pe.OPTIONAL_HEADER.ImageBase
text = [s for s in pe.sections if s.Name.startswith(b'.text')][0]
code = text.get_data()
tva = base + text.VirtualAddress
md = capstone.Cs(capstone.CS_ARCH_X86, capstone.CS_MODE_32)
img = pe.get_memory_mapped_image()


def u32(va):
    return struct.unpack_from('<I', img, va - base)[0]


out = []
for m in re.finditer(rb'\xff\x24[\x85\x8d\x95\x9d\xb5\xbd]', code):
    pos = m.start()
    table = struct.unpack_from('<I', code, pos + 3)[0]
    best = None
    for back in range(48, 4, -1):
        ins = list(md.disasm(code[pos - back:pos + 7], tva + pos - back))
        if ins and ins[-1].address == tva + pos and ins[-1].mnemonic == 'jmp':
            best = ins
            break
    if not best:
        continue
    limit = None
    second = None
    for i in best:
        if i.mnemonic == 'cmp' and ',' in i.op_str:
            try:
                limit = int(i.op_str.split(',')[1].strip(), 0)
            except ValueError:
                pass
        if i.mnemonic == 'movzx' and 'byte ptr [' in i.op_str and '+ 0x' in i.op_str:
            mm = re.search(r'\+ (0x[0-9a-f]+)\]', i.op_str)
            if mm:
                second = int(mm.group(1), 16)
    if limit is None or limit < minimum:
        continue
    out.append((tva + pos, limit, table, second))

for va, limit, table, second in out:
    print(hex(va), 'cases', limit + 1, 'table', hex(table), 'index', hex(second) if second else '-')
