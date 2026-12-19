import sys, re, struct, json, numpy as np
sys.path.insert(0,'/tmp/w')
from pe import Exe
def run(v):
    e=Exe('/tmp/p150/lol%s.exe'%v); img=e.img
    a=np.frombuffer(img[:len(img)//4*4],dtype='<u4')
    tds={}
    for m in re.finditer(rb'\.\?A[VU][^\0]{1,400}?@@\0', img):
        tds[e.base+m.start()-8]=m.group()[:-1].decode('latin1')
    idx=np.nonzero(np.isin(a,np.array(list(tds),dtype='<u4')))[0]
    cols={}
    for i in idx:
        col=int(e.base+i*4-12)
        if e.u32(col)==0 and (e.u32(col+16)-e.base)<len(img): cols[col]=tds[int(a[i])]
    idx2=np.nonzero(np.isin(a,np.array(list(cols),dtype='<u4')))[0]
    out={}
    for i in idx2:
        col=int(a[i]); vt=int(e.base+i*4+4)
        off=e.u32(col+4); chd=e.u32(col+16)
        try:
            n=e.u32(chd+8); arr=e.u32(chd+12)
            bases=[]
            for k in range(n):
                bcd=e.u32(arr+4*k); td=e.u32(bcd); mdisp=struct.unpack('<i',struct.pack('<I',e.u32(bcd+8)))[0]
                bases.append((tds.get(td,'?'),mdisp))
        except Exception: continue
        for name,md in bases:
            if md==off and name.startswith('.?AV?$OnNetworkRegister@U'):
                pkt=name[len('.?AV?$OnNetworkRegister@U'):-4]
                h=e.u32(vt+8)
                out.setdefault(pkt,[]).append(dict(cls=cols[col],vt=vt,h=h))
    json.dump(out,open('/tmp/w/onrh%s.json'%v,'w'),indent=0)
    print(v,len(out))
for v in ('132','150'): run(v)
