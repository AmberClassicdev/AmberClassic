import sys, json, pickle, re, bisect
sys.path.insert(0,'/tmp/w')
M,A,B,stA,stB=pickle.load(open('/tmp/w/match.pkl','rb'))
insA=pickle.load(open('/tmp/w/ins132.pkl','rb')); insB=pickle.load(open('/tmp/w/ins150.pkl','rb'))
posA={a:i for i,(a,_,_) in enumerate(insA)}; posB={a:i for i,(a,_,_) in enumerate(insB)}
from pe import Exe
eA=Exe('/tmp/p150/lol132.exe'); eB=Exe('/tmp/p150/lol150.exe')
def block(ins,pos,e,va,end):
    i=pos.get(va)
    if i is None: return None
    calls=[];strs=[];n=0
    while n<150:
        a,m,op=ins[i]; n+=1
        if m=='call' and op.startswith('0x'): calls.append(int(op,16))
        for h in re.findall(r'0x[0-9a-f]+',op):
            s=e.cstr(int(h,16))
            if s: strs.append(s)
        if m=='ret': break
        if m=='jmp' and op.startswith('0x') and int(op,16)==end: break
        i+=1
    return dict(calls=calls,strs=strs,n=n)
def run(cfile,ins,pos,e):
    c=json.load(open(cfile)); out={}
    # find common jump target (the switch end): most frequent jmp destination among blocks
    from collections import Counter
    cnt=Counter()
    for op,d in c.items():
        i=pos[d['handler']]
        for k in range(i,i+150):
            if ins[k][1]=='jmp' and ins[k][2].startswith('0x'): cnt[int(ins[k][2],16)]+=1; break
    end=cnt.most_common(1)[0][0]
    for op,d in c.items(): out[int(op)]=dict(handler=d['handler'],**block(ins,pos,e,d['handler'],end))
    return out,end
ca,endA=run('/tmp/p150/c132.json',insA,posA,eA); cb,endB=run('/tmp/p150/c150.json',insB,posB,eB)
print(hex(endA),hex(endB))
pickle.dump((ca,cb),open('/tmp/w/cases.pkl','wb'))
def sim(x,y):
    a=set(M.get(f,('u',f)) for f in x['calls']); b=set(y['calls'])
    sa=set(x['strs']); sb=set(y['strs'])
    inter=len(a&b)+len(sa&sb); uni=len(a|b)+len(sa|sb)
    return inter/uni if uni else 0
S={}
for o1,x in ca.items():
    best=sorted(((sim(x,y),o2) for o2,y in cb.items()),reverse=True)[:3]
    S[o1]=best
    print(hex(o1), len(x['calls']), ' '.join('%s:%.2f'%(hex(o),s) for s,o in best), x['strs'][:2])
pickle.dump(S,open('/tmp/w/sim.pkl','wb'))
