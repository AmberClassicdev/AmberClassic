import sys,pickle,json; sys.path.insert(0,'/tmp/w')
from pe import Exe
A=Exe('/tmp/p150/lol132.exe'); B=Exe('/tmp/p150/lol150.exe')
ca={int(k):d['handler'] for k,d in json.load(open('/tmp/p150/c132.json')).items()}
cb={int(k):d['handler'] for k,d in json.load(open('/tmp/p150/c150.json')).items()}
ENDA,ENDB=0x7fafe7,0x823556
def show(e,va,end,n):
    out=[]
    for i in e.dis(va,0x400):
        s=''
        for t in i.op_str.replace(',',' ').replace('[',' ').replace(']',' ').split():
            if t.startswith('0x') and len(t)>6:
                try:
                    c=e.cstr(int(t,16)); s+=(' "'+c[:40]+'"') if c else ''
                except: pass
        out.append('%x %s %s%s'%(i.address,i.mnemonic,i.op_str,s))
        if (i.mnemonic=='jmp') or len(out)>=n or i.mnemonic=='ret': break
    return out
n=int(sys.argv[1])
for p in sys.argv[2:]:
    x,y=[int(t,16) for t in p.split(':')]
    l=show(A,ca[x],ENDA,n); r=show(B,cb[y],ENDB,n)
    print('==== 132 %02X  vs  150 %02X'%(x,y))
    for i in range(max(len(l),len(r))):
        print('%-60s | %s'%(l[i] if i<len(l) else '', r[i] if i<len(r) else ''))
