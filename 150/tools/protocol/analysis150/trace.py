import sys,re,json; sys.path.insert(0,'/tmp/w')
from pe import Exe
REGS=['eax','ebx','ecx','edx','esi','edi','ebp']
SZ={'byte':1,'word':2,'dword':4,'qword':8,'xmmword':16}
class Tracer:
    def __init__(s,e): s.e=e; s.cache={}
    def run(s,va,regs,stack,depth=3,n=400,ebpslots=None):
        """regs: {reg:off}, stack: {esp_offset_at_entry: off}. returns set of (size,off)"""
        key=(va,tuple(sorted(regs.items())),tuple(sorted(stack.items())),depth)
        if key in s.cache: return s.cache[key]
        s.cache[key]=set()
        acc=set(); delta=0; regs=dict(regs); stk={k:v for k,v in stack.items()}  # stack keyed by offset from entry esp
        pending=[]  # pushed values (off or None) since last call
        ebpbase=None; ebps=dict(ebpslots or {})
        k=0
        for i in s.e.dis(va,0x1800):
            k+=1; m=i.mnemonic; op=i.op_str
            # memory operand
            for mm in re.finditer(r'(byte|word|dword|qword|xmmword) ptr \[(e[a-z]{2})(?: \+ (0x[0-9a-f]+|\d+))?\]',op):
                r=mm.group(2); c=int(mm.group(3),0) if mm.group(3) else 0
                if r in regs: acc.add((mm.group(1),regs[r]+c))
                if r=='esp':
                    pass
            parts=op.split(', ')
            dst=parts[0] if parts else ''
            if m=='push':
                v=None
                if op in regs: v=regs[op]
                mm=re.match(r'dword ptr \[esp \+ (0x[0-9a-f]+|\d+)\]$',op)
                if mm:
                    so=int(mm.group(1),0)-delta
                    if so in stk: v=stk[so]
                delta+=4; pending.append(v)
                if v is not None: stk[-delta]=v
                continue
            if m=='pop':
                delta-=4
                if op in regs: regs.pop(op)
                if pending: pending.pop()
                continue
            if m=='sub' and re.match(r'esp, (0x[0-9a-f]+|\d+)$',op): delta+=int(parts[1],0); continue
            if m=='add' and re.match(r'esp, (0x[0-9a-f]+|\d+)$',op): delta-=int(parts[1],0); pending=[]; continue
            if m=='call':
                if op.startswith('0x') and depth>0:
                    t=int(op,16)
                    cst={}
                    for idx,v in enumerate(reversed(pending)):
                        if v is not None: cst[4+4*idx]=v
                    creg={r:o for r,o in regs.items() if r in ('ecx','eax','edx','esi','edi','ebx')}
                    if cst or creg:
                        acc|=s.run(t,creg,cst,depth-1,n)
                pending=[]
                for r in ('eax','ecx','edx'): regs.pop(r,None)
                continue
            if m in ('ret','jmp') and (m=='ret' or not op.startswith('0x')): break
            if m=='jmp':
                break
            if m=='mov' and op=='ebp, esp': ebpbase=-delta; continue
            if m=='mov' and len(parts)==2:
                d,src=parts
                mm=re.match(r'dword ptr \[ebp \+ (0x[0-9a-f]+|\d+)\]$',src)
                if d in REGS and mm:
                    X=int(mm.group(1),0)
                    if ebpbase is not None and (X+ebpbase) in stk: regs[d]=stk[X+ebpbase]; continue
                    if X in ebps: regs[d]=ebps[X]; continue
                if d in REGS:
                    if src in regs: regs[d]=regs[src]; continue
                    mm=re.match(r'dword ptr \[esp \+ (0x[0-9a-f]+|\d+)\]$',src)
                    if mm:
                        so=int(mm.group(1),0)-delta
                        if so in stk: regs[d]=stk[so]; continue
                    regs.pop(d,None); continue
                mm=re.match(r'dword ptr \[esp \+ (0x[0-9a-f]+|\d+)\]$',d)
                if mm and src in regs: stk[int(mm.group(1),0)-delta]=regs[src]; continue
                continue
            if m=='lea' and len(parts)==2:
                d,src=parts
                mm=re.match(r'\[(e[a-z]{2})(?: \+ (0x[0-9a-f]+|\d+))?\]$',src)
                if d in REGS:
                    if mm and mm.group(1) in regs:
                        regs[d]=regs[mm.group(1)]+(int(mm.group(2),0) if mm.group(2) else 0)
                        acc.add(('lea',regs[d]))
                    else: regs.pop(d,None)
                continue
            if m=='add' and len(parts)==2 and parts[0] in regs and re.match(r'(0x[0-9a-f]+|\d+)$',parts[1]):
                regs[parts[0]]+=int(parts[1],0); continue
            if len(parts)>=1 and parts[0] in REGS and m not in ('cmp','test','push'):
                regs.pop(parts[0],None)
            if k>=n: break
        s.cache[key]=acc
        return acc
def fmt(f): 
    return sorted({(o,t) for t,o in f if t!='lea' and o>=0 and o<5000})
if __name__=='__main__':
    A=Tracer(Exe('/tmp/p150/lol132.exe')); B=Tracer(Exe('/tmp/p150/lol150.exe'))
    print(fmt(A.run(int(sys.argv[1],16),{},{4:0})))
