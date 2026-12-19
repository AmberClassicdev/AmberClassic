import pickle, re, sys, bisect, json
v=sys.argv[1]
ins=pickle.load(open('/tmp/w/ins%s.pkl'%v,'rb'))
_,_,_,stA,stB=pickle.load(open('/tmp/w/match.pkl','rb'))
st=stA if v=='132' else stB
out=[]
for i,(a,m,op) in enumerate(ins):
    if m!='call' or op.startswith('0x'): continue
    back=ins[max(0,i-40):i]
    if not any(mm=='mov' and re.search(r'dword ptr \[e.x \+ 0x30\]$',o) for _,mm,o in back[-4:]): continue
    pushes=[]
    for _,mm,o in reversed(back):
        if mm=='push': pushes.append(o)
        if len(pushes)==4: break
    if len(pushes)<4 or pushes[2] not in ('1','2','3','4','5','6','7','ebp','ebx','edi','esi'): continue
    stores=[o.split(', ')[1] for aa,mm,o in back if mm=='mov' and re.match(r'byte ptr \[(esp|ebp|e.x|e.i)[^\]]*\], (0x[0-9a-f]+|\d+)$',o)]
    f=st[bisect.bisect_right(st,a)-1]
    out.append((hex(a),hex(f),pushes,stores[-2:]))
print(v,len(out))
for r in out: print(*r)
