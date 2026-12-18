import struct
def parse(b):
    assert b[:4]==b'RLSM'
    p=4; maj,mino,proj,rel=struct.unpack_from('<HHII',b,p); p+=12
    nd,=struct.unpack_from('<I',b,p); p+=4
    dirs=[struct.unpack_from('<5I',b,p+20*i) for i in range(nd)]; p+=20*nd
    nf,=struct.unpack_from('<I',b,p); p+=4
    files=[struct.unpack_from('<II16sIIIII',b,p+44*i) for i in range(nf)]; p+=44*nf
    ns,sz=struct.unpack_from('<II',b,p); p+=8
    strs=b[p:p+sz].split(b'\0')[:ns]; strs=[s.decode('latin1') for s in strs]
    parent={}
    for i,(n,ds,dc,fs,fc) in enumerate(dirs):
        for j in range(ds,ds+dc):
            if j!=i: parent[j]=i
    def dpath(i):
        parts=[]
        while i in parent: parts.append(strs[dirs[i][0]]); i=parent[i]
        return '/'.join(reversed(parts))
    out=[]
    for i,(n,ds,dc,fs,fc) in enumerate(dirs):
        dp=dpath(i)
        for k in range(fs,fs+fc):
            f=files[k]; v=f[1]; ver='%d.%d.%d.%d'%(v>>24,(v>>16)&255,(v>>8)&255,v&255)
            out.append(dict(path=(dp+'/' if dp else '')+strs[f[0]],ver=ver,md5=f[2].hex(),deploy=f[3],size=f[4]))
    return dict(rel='%d.%d.%d.%d'%(rel>>24,(rel>>16)&255,(rel>>8)&255,rel&255),files=out)
