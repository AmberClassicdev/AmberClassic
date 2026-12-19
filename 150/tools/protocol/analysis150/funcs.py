import sys, re, pickle, hashlib, capstone
sys.path.insert(0,'/tmp/w')
from pe import Exe
v=sys.argv[1]
e=Exe('/tmp/p150/lol%s.exe'%v)
md=capstone.Cs(capstone.CS_ARCH_X86, capstone.CS_MODE_32); md.skipdata=True
o0=e.text.VirtualAddress; code=e.img[o0:o0+e.text.Misc_VirtualSize]
ins=[]  # (addr, mnem, ops)
for a,sz,m,op in md.disasm_lite(code, e.t0):
    ins.append((a,m,op))
print(len(ins), file=sys.stderr)
pickle.dump(ins, open('/tmp/w/ins%s.pkl'%v,'wb'))
