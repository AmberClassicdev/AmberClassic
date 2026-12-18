"""xref.py exe "string" : VA of the string, code addresses pushing/using it, and the enclosing switch case."""
import sys, struct, re, pefile
path, needle = sys.argv[1], sys.argv[2].encode()
pe = pefile.PE(path, fast_load=True)
base = pe.OPTIONAL_HEADER.ImageBase
img = pe.get_memory_mapped_image()
for m in re.finditer(re.escape(needle), img):
    va = base + m.start()
    refs = [base + r.start() for r in re.finditer(re.escape(struct.pack('<I', va)), img)]
    print('string', hex(va), 'refs', [hex(r) for r in refs[:10]])
