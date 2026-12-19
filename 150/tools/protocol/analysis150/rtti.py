import sys, re, struct, json, numpy as np
sys.path.insert(0,'/tmp/w')
from pe import Exe
def run(v):
    e=Exe('/tmp/p150/lol%s.exe'%v); img=e.img
    # index all aligned dwords in data sections
    refs={}
    a=np.frombuffer(img[:len(img)//4*4],dtype='<u4')
    tds={}
    for m in re.finditer(rb'\.\?AV[^\0]{1,400}?@@\0', img):
        tds[e.base+m.start()-8]=m.group()[:-1].decode('latin1')
    idx=np.nonzero(np.isin(a,np.array(list(tds),dtype='<u4')))[0]
    cols={}
    for i in idx:
        col=int(e.base+i*4-12)
        if e.u32(col)==0: cols[col]=tds[int(a[i])]
    idx2=np.nonzero(np.isin(a,np.array(list(cols),dtype='<u4')))[0]
    res={}
    for i in idx2:
        res.setdefault(cols[int(a[i])],[]).append(int(e.base+i*4+4))
    json.dump(res,open('/tmp/w/rtti%s.json'%v,'w'))
    print(v,len(tds),len(cols),len(res),sum('OnNetworkRegister@UPKT' in k and k.startswith('.?AV?$OnNetworkRegister') for k in res))
for v in ('132','150'): run(v)
