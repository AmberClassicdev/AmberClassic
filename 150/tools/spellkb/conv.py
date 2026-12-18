import struct
class R:
    def __init__(s,b): s.b=b; s.p=0
    def u8(s): v=s.b[s.p]; s.p+=1; return v
    def i32(s): v=struct.unpack_from('<i',s.b,s.p)[0]; s.p+=4; return v
    def raw(s,n): v=s.b[s.p:s.p+n]; s.p+=n; return v
    def str(s):
        n=struct.unpack_from('<I',s.b,s.p)[0]; s.p+=4
        return s.raw(n)
def conv(b):
    r=R(b); out=bytearray(b'\x1bLuaQ\x00\x01\x04\x08\x04\x08\x00'); r.p=12
    def S(x): out.extend(struct.pack('<Q',len(x))); out.extend(x)
    def I(v): out.extend(struct.pack('<i',v))
    def proto():
        S(r.str()); I(r.i32()); I(r.i32()); out.extend(r.raw(4))
        n=r.i32(); I(n); out.extend(r.raw(4*n))
        n=r.i32(); I(n)
        for _ in range(n):
            t=r.u8(); out.append(t)
            if t==1: out.append(r.u8())
            elif t==3: out.extend(r.raw(8))
            elif t==4: S(r.str())
        n=r.i32(); I(n)
        for _ in range(n): proto()
        n=r.i32(); I(n); out.extend(r.raw(4*n))
        n=r.i32(); I(n)
        for _ in range(n): S(r.str()); I(r.i32()); I(r.i32())
        n=r.i32(); I(n)
        for _ in range(n): S(r.str())
    proto(); return bytes(out)
