import sys,pickle,re,json,bisect;sys.path.insert(0,'/tmp/w')
from pe import Exe
v=sys.argv[1]; ADD=int(sys.argv[2],16); TREG=sys.argv[3]
e=Exe('/tmp/p150/lol%s.exe'%v)
ins=pickle.load(open('ins%s.pkl'%v,'rb'))
A=[a for a,_,_ in ins]
IMM=re.compile(r'(0x[0-9a-f]+|\d+)$')
R=['eax','ebx','ecx','edx','esi','edi','ebp']
tables={}   # table -> list of (name, site)
order=[]
def walk(start,regs,depth=0,seen=None):
    i=bisect.bisect_left(A,start)
    if i>=len(A) or A[i]!=start: return False
    regs=dict(regs); n=0; found=False
    while i<len(ins) and n<4000:
        a,m,o=ins[i]; n+=1; p=o.split(', ')
        if m=='ret': break
        if m=='mov' and len(p)==2 and p[0] in R:
            regs[p[0]]=int(p[1],16) if p[1].startswith('0x') and IMM.match(p[1]) else (regs.get(p[1]) if p[1] in R else None)
        elif m in('lea','add','sub','xor','and','or','pop','movzx','imul','shl','shr') and p[0] in R:
            regs[p[0]]=None
        if m=='call' and IMM.match(o):
            t=int(o,16)
            if t==ADD:
                name=None
                for a2,m2,o2 in reversed(ins[max(0,i-12):i]):
                    if m2=='push' and o2.startswith('0x'):
                        s=e.cstr(int(o2,16))
                        if s: name=s;break
                tb=regs.get(TREG)
                tables.setdefault(tb,[]).append((name,hex(a))) if not (tb is None and depth==0 and False) else None
                found=True
            elif depth<6 and e.t0<=t<e.t1 and (t,tuple(sorted((k,v) for k,v in regs.items() if v))) not in seen:
                seen.add((t,tuple(sorted((k,v) for k,v in regs.items() if v))))
                if walk(t,regs,depth+1,seen): found=True
            for r in('eax','ecx','edx'): regs[r]=None
        i+=1
    return found
# entry points: all call targets whose function contains AddVar calls, handled by walking from every call target near AddVar sites
sites=[i for i,(a,m,o) in enumerate(ins) if m=='call' and o==hex(ADD)]
targets=sorted({int(o,16) for a,m,o in ins if m=='call' and IMM.match(o) and e.t0<=int(o,16)<e.t1})
starts=set()
for i in sites:
    j=bisect.bisect_right(targets,ins[i][0])-1; starts.add(targets[j])
# also callers of those starts (one level up) to propagate table registers
seen=set()
for s in sorted(starts):
    walk(s,{},0,seen)
out={}
for tb,l in tables.items():
    names=[];
    for nm,site in l:
        if nm not in names: names.append(nm)
    out[hex(tb) if tb else 'None']=names
json.dump(out,open('tab%s.json'%v,'w'),indent=0)
for k,vv in sorted(out.items()): print(k,len(vv),' '.join(str(x) for x in vv))
