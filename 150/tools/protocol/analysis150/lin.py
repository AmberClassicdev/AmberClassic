import pickle,bisect,sys
v=sys.argv[1];s=int(sys.argv[2],16);n=int(sys.argv[3])
ins=pickle.load(open('/tmp/w/ins%s.pkl'%v,'rb'));A=[a for a,_,_ in ins]
i=bisect.bisect_left(A,s)
for a,m,o in ins[i:i+n]:
    if m!='int3': print(hex(a),m,o)
