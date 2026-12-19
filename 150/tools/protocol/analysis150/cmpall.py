import sys,json,pickle; sys.path.insert(0,'/tmp/w')
from trace import *
EA=Exe('/tmp/p150/lol132.exe'); EB=Exe('/tmp/p150/lol150.exe')
A=Tracer(EA); B=Tracer(EB)
a=json.load(open('/tmp/w/onrh132.json')); b=json.load(open('/tmp/w/onrh150.json'))
def hs(d,p):
    r={}
    for x in d.get(p,[]):
        if 'OnNetworkRegister' in x['cls']: continue
        r.setdefault(x['h'],[]).append(x['cls'][4:-2])
    return r
def ext(f):
    return max((o+{'byte':1,'word':2,'dword':4,'qword':8,'xmmword':16}.get(t,0) for o,t in f),default=0)
out={}
for p in sorted(set(a)&set(b)):
    fa=set(); fb=set()
    for h in hs(a,p): fa|=set(fmt(A.run(h,{},{4:0},depth=4)))
    for h in hs(b,p): fb|=set(fmt(B.run(h,{},{4:0},depth=4)))
    out[p]=(sorted(fa),sorted(fb))
    print('%-38s %s  ext %d/%d'%(p[4:-2],'SAME' if fa==fb else 'DIFF',ext(fa),ext(fb)))
    if fa!=fb: print('      132-only',sorted(fa-fb),'\n      150-only',sorted(fb-fa))
ca={int(k):d['handler'] for k,d in json.load(open('/tmp/p150/c132.json')).items()}
cb={int(k):d['handler'] for k,d in json.load(open('/tmp/p150/c150.json')).items()}
print('==== world switch')
for pr in open('/tmp/w/wwpairs.txt').read().split():
    x,y=[int(t,16) for t in pr.split(':')]
    fa=set(fmt(A.run(ca[x],{},{},depth=4,ebpslots={0xc:0}))); fb=set(fmt(B.run(cb[y],{},{},depth=4,ebpslots={0xc:0})))
    out[pr]=(sorted(fa),sorted(fb))
    print('%s %s ext %d/%d'%(pr,'SAME' if fa==fb else 'DIFF',ext(fa),ext(fb)))
    if fa!=fb: print('      132-only',sorted(fa-fb),'\n      150-only',sorted(fb-fa))
pickle.dump(out,open('/tmp/w/fields_all.pkl','wb'))
