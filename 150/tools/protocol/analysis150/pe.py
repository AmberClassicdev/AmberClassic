import struct, pefile, capstone, re
class Exe:
    def __init__(s, path):
        s.pe = pefile.PE(path, fast_load=True)
        s.base = s.pe.OPTIONAL_HEADER.ImageBase
        s.img = s.pe.get_memory_mapped_image()
        s.md = capstone.Cs(capstone.CS_ARCH_X86, capstone.CS_MODE_32)
        s.text = [x for x in s.pe.sections if x.Name.startswith(b'.text')][0]
        s.t0 = s.base + s.text.VirtualAddress; s.t1 = s.t0 + s.text.Misc_VirtualSize
    def u32(s, va): return struct.unpack_from('<I', s.img, va - s.base)[0]
    def find_all(s, pat):
        out=[]; i=s.img.find(pat)
        while i>=0: out.append(i+s.base); i=s.img.find(pat,i+1)
        return out
    def cstr(s, va, n=300):
        o=va-s.base
        if not (0<=o<len(s.img)): return None
        e=s.img.find(b'\0',o,o+n); b=s.img[o:e]
        if len(b)>=3 and all(32<=c<127 or c in (9,10) for c in b): return b.decode()
    def dis(s, va, n=400):
        o=va-s.base
        return list(s.md.disasm(s.img[o:o+n], va))
    def rtti(s):
        """name -> list of vtables"""
        res={}
        for m in re.finditer(rb'\.\?AV[^\0]{1,400}?@@\0', s.img):
            td = s.base + m.start() - 8
            name = m.group()[:-1].decode('latin1')
            # COL: sig(4) off(4) cdoff(4) pTD(4) pCHD(4)
            for ref in s.find_all(struct.pack('<I', td)):
                col = ref - 12
                if s.u32(col) != 0: continue
                for vref in s.find_all(struct.pack('<I', col)):
                    res.setdefault(name, []).append(vref + 4)
        return res
