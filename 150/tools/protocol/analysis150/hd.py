import sys,json;sys.path.insert(0,'/tmp/w')
from pe import Exe
v=sys.argv[1]; key=sys.argv[2]; n=int(sys.argv[3]) if len(sys.argv)>3 else 80
e=Exe('/tmp/p150/lol%s.exe'%v)
if key.startswith('0x') or len(key)<=2:
    c={int(k):d['handler'] for k,d in json.load(open('/tmp/p150/c%s.json'%v)).items()}
    va=c[int(key,16)]
elif key.startswith('@'): va=int(key[1:],16)
else:
    d=json.load(open('/tmp/w/onrh%s.json'%v))
    ks=[k for k in d if key in k]; print(ks)
    va=[x['h'] for x in d[ks[0]] if 'OnNetworkRegister' not in x['cls']][0]
print('handler',hex(va))
k=0
for i in e.dis(va,0x1000):
    s=''
    for t in i.op_str.replace(',',' ').replace('[',' ').replace(']',' ').split():
        if t.startswith('0x') and len(t)>7:
            try:
                cs=e.cstr(int(t,16)); s+=(' "'+cs[:50]+'"') if cs else ''
            except: pass
    print(hex(i.address),i.mnemonic,i.op_str,s)
    k+=1
    if k>=n or i.mnemonic=='ret': break
