import sys, json, pickle; sys.path.insert(0,'/tmp/w')
from blk import ratio
FA,FB=pickle.load(open('/tmp/w/feat2.pkl','rb'))
def sim(o1,o2):
    s1,c1,t1,_=FA[o1]; s2,c2,t2,_=FB[o2]
    r=ratio(s1[:200],s2[:200])
    if c1 and c2:
        cr=sum(max(ratio(x,y) for y in c2) for x in c1)/max(len(c1),len(c2))
    else: cr=1.0 if not c1 and not c2 else 0.0
    st=len(set(t1)&set(t2))/len(set(t1)|set(t2)) if (t1 or t2) else None
    v=0.5*r+0.5*cr
    if st is not None: v=0.5*v+0.5*st
    return v
exec(open('/tmp/w/gaps.py').read().split('def t(')[0])
def typ(c,o,onr): return 'W' if str(o) in c else ('R' if o in onr else '-')
res={}
for (p1,p2),(q1,q2) in zip(anch,anch[1:]):
    res[p1]=(p2,'anchor',1.0)
    g1=list(range(p1+1,q1)); g2=list(range(p2+1,q2))
    n,m=len(g1),len(g2)
    S=[[0]*(m+1) for _ in range(n+1)]; P=[[None]*(m+1) for _ in range(n+1)]
    def sc(i,j):
        x,y=g1[i],g2[j]; tx,ty=typ(a,x,oa),typ(b,y,ob)
        if tx=='W' and ty=='W': return 0.3+sim(x,y)
        if tx==ty: return 0.35
        return 0.02
    for i in range(n+1):
        for j in range(m+1):
            best=(-1,None)
            if i>0: best=max(best,(S[i-1][j],'u'))
            if j>0: best=max(best,(S[i][j-1],'l'))
            if i>0 and j>0: best=max(best,(S[i-1][j-1]+sc(i-1,j-1),'d'))
            if i or j: S[i][j],P[i][j]=best
    i,j=n,m
    while i or j:
        d=P[i][j]
        if d=='d': res[g1[i-1]]=(g2[j-1],typ(a,g1[i-1],oa)+typ(b,g2[j-1],ob),sc(i-1,j-1)); i-=1;j-=1
        elif d=='u': res[g1[i-1]]=(None,typ(a,g1[i-1],oa),0); i-=1
        else: res[('new',g2[j-1])]=(g2[j-1],'new '+typ(b,g2[j-1],ob),0); j-=1
pickle.dump(res,open('/tmp/w/map.pkl','wb'))
for k in sorted(res,key=lambda k:(k if isinstance(k,int) else k[1]+0.5) if isinstance(k,int) else -1):
    pass
rows=[]
for k,(t,kind,s) in res.items():
    if isinstance(k,int) and k>=0 and k<0xF6: rows.append((k,t,kind,s))
for k,t,kind,s in sorted(rows):
    print('%02X -> %s  %-6s %.2f %s'%(k,'%02X'%t if t is not None else '--',kind,s, oa.get(k,'')))
print('new in 150:',' '.join('%02X%s'%(k[1],res[k][1][-1]) for k in res if isinstance(k,tuple)))
