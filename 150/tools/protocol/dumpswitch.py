"""dumpswitch.py exe jmpVA : print the instructions before the jmp, then opcode -> handler VA."""
import sys, struct, pefile, capstone, json
path, jva = sys.argv[1], int(sys.argv[2], 16)
pe = pefile.PE(path, fast_load=True)
base = pe.OPTIONAL_HEADER.ImageBase
img = pe.get_memory_mapped_image()
md = capstone.Cs(capstone.CS_ARCH_X86, capstone.CS_MODE_32)
md.detail = False
off = jva - base
for back in range(60, 4, -1):
    ins = list(md.disasm(img[off - back:off + 7], jva - back))
    if ins and ins[-1].address == jva:
        break
for i in ins:
    print(hex(i.address), i.mnemonic, i.op_str)
