"""Opens a 0xFF batch packet of a LoL 2012 player replay (channel 3) into whole packets (opcode, u32 net id, data)."""
import struct
def unbatch(b, ext_first=False):
    n=b[1]; p=2; sz=b[p]; p+=1; first=b[p:p+sz]; p+=sz; out=[first]
    op=first[0]; nid=struct.unpack('<I',first[1:5])[0]
    for i in range(n-1):
        fl=b[p]; p+=1; size=fl>>2
        if ext_first and size==0x3f: size=b[p]; p+=1
        if not fl&1: op=b[p]; p+=1
        if fl&2: nid=(nid+struct.unpack('<b',b[p:p+1])[0])&0xffffffff; p+=1
        else: nid=struct.unpack('<I',b[p:p+4])[0]; p+=4
        if not ext_first and size==0x3f: size=b[p]; p+=1
        out.append(bytes([op])+struct.pack('<I',nid)+b[p:p+size]); p+=size
    if p!=len(b): raise ValueError('batch %d/%d'%(p,len(b)))
    return out
