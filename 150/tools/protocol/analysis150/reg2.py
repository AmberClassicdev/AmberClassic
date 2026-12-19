import sys,pickle,re,json;sys.path.insert(0,'/tmp/w')
from pe import Exe
def run(v,addvar):
    e=Exe('/tmp/p150/lol%s.exe'%v)
    ins=pickle.load(open('ins%s.pkl'%v,'rb'))
    groups=[];cur=None;regs={}
    for i,(a,m,o) in enumerate(ins):
        if m in('ret','int3'):
            if cur: groups.append(cur); cur=None
            regs={}
            continue
        p=o.split(', ')
        if m=='mov' and len(p)==2 and re.match(r'e[a-z][a-z]$',p[0]):
            regs[p[0]]=p[1] if re.match(r'(0x[0-9a-f]+|\d+)$',p[1]) else None
        if m=='xor' and len(p)==2 and p[0]==p[1]: regs[p[0]]='0'
        if m=='call' and o==addvar:
            name=None
            for a2,m2,o2 in reversed(ins[max(0,i-12):i]):
                if m2=='push' and o2.startswith('0x'):
                    s=e.cstr(int(o2,16))
                    if s: name=s;break
            st=None
            for a2,m2,o2 in ins[i+1:i+10]:
                if m2=='mov' and o2.startswith('dword ptr [') and not o2.endswith('eax'):
                    st=o2.split(', ')[1]; break
            if st and not st[0].isdigit(): st=regs.get(st) or st
            if cur is None: cur={'start':a,'vars':[]}
            cur['vars'].append((name,st))
    return groups
A=run('132','0x855ee0'); B=run('150','0x409af0')
json.dump([A,B],open('regs.json','w'))
for nm,G in(('132',A),('150',B)):
    print('=====',nm)
    for g in G:
        print(hex(g['start']),len(g['vars']))
        print('   ',' '.join('%s/%s'%(n,s) for n,s in g['vars']))
