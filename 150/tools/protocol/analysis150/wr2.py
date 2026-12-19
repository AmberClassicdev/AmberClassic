import pickle, re, sys, bisect, collections
v=sys.argv[1]; W=set(int(x,16) for x in sys.argv[2:])
ins=pickle.load(open('/tmp/w/ins%s.pkl'%v,'rb'))
cnt=collections.Counter()
for i,(a,m,op) in enumerate(ins):
    if m in ('call','jmp') and op.startswith('0x') and int(op,16) in W:
        back=ins[max(0,i-14):i]
        pushes=[o for _,mm,o in reversed(back) if mm=='push'][:3]
        stores=[o.split(', ')[1] for _,mm,o in back if mm=='mov' and re.match(r'byte ptr \[esp[^\]]*\], 0x[0-9a-f]+$',o)]
        print(hex(a),op,pushes,stores[-1:])
