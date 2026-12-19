import sys,json,re;sys.path.insert(0,'/tmp/w')
from pe import Exe
v=sys.argv[1]; key=sys.argv[2]; n=int(sys.argv[3]) if len(sys.argv)>3 else 60
e=Exe('/tmp/p150/lol%s.exe'%v)
if key.startswith('0x'):
    c={int(k):d['handler'] for k,d in json.load(open('/tmp/p150/c%s.json'%v)).items()}; va=c[int(key,16)]
elif key.startswith('@'): va=int(key[1:],16)
else:
    d=json.load(open('/tmp/w/onrh%s.json'%v)); ks=[k for k in d if k.endswith('_'+key+'_s') or k=='PKT_'+key+'_s']
    va=[x['h'] for x in d[ks[0]] if 'OnNetworkRegister' not in x['cls']][0]
out=[]
for i in e.dis(va,0x800):
    if i.mnemonic=='int3': continue
    s=i.op_str
    if re.search(r'\[e(ax|bx|cx|dx|si|di|bp) \+ (0x[0-9a-f]{1,3}|\d)\]',s) or i.mnemonic in('call','ret') or ('ebp + 8' in s) or ('esp + 4]' in s):
        out.append('%x %s %s'%(i.address,i.mnemonic,s))
    if i.mnemonic=='ret' or len(out)>=n: break
print('\n'.join(out))
