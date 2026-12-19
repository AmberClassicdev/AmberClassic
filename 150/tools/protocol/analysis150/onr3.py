import sys, json, struct, re
sys.path.insert(0,'/tmp/w')
from pe import Exe
v=sys.argv[1]; names=sys.argv[2:]
e=Exe('/tmp/p150/lol%s.exe'%v)
r=json.load(open('/tmp/w/rtti%s.json'%v))
code=e.img[e.text.VirtualAddress:e.text.VirtualAddress+e.text.Misc_VirtualSize]
def fn(va,n=80):
    out=[]
    for i in e.dis(va,1200):
        out.append(i)
        if i.mnemonic=='ret' or len(out)>=n: break
    return out
def ops(start,depth,seen,n=80):
    if depth<0 or start in seen: return []
    seen.add(start); res=[]
    for i in fn(start,n):
        m=re.match(r'word ptr \[e.x \+ 8\], (0x[0-9a-f]+|\d+)$', i.op_str)
        if i.mnemonic=='mov' and m: res.append(int(m.group(1),0))
        for h in re.findall(r'0x[0-9a-f]+', i.op_str):
            t=int(h,16)
            if e.t0<=t<e.t1 and (i.mnemonic=='call' or (i.mnemonic=='mov' and 'dword ptr' in i.op_str)):
                res+=ops(t, depth-1, seen)
    return res
for nm in names:
    vt=r['.?AV?$OnNetworkRegister@U%s@@@@'%nm][0]
    pat=struct.pack('<I',vt); i=code.find(pat); sites=[]
    while i>=0: sites.append(e.t0+i); i=code.find(pat,i+1)
    for s in sites:
        print(nm, hex(s), sorted(set(hex(o) for o in ops(s-4,3,set(),n=60))))
