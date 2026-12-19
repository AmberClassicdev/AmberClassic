import sys, glob, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swfabc import *
root = sys.argv[1]; outp = sys.argv[2]
files = sorted(glob.glob(root + '/**/*.dat', recursive=True)) + sorted(glob.glob(root + '/**/*.swf', recursive=True))
out = open(outp, 'w')
for p in files:
    try: abcs = load_all([p])
    except Exception as e: print('ERR', p, e); continue
    rel = os.path.relpath(p, root)
    for _, a in abcs:
        named = {}
        for i, name, ins, cls in classes(a):
            named[ins['iinit']] = (name, 'constructor')
            named[cls['cinit']] = (name, 'cinit')
            for t in ins['traits'] + cls['traits']:
                if 'method' in t: named[t['method']] = (name, a.mn(t['name']) + {1:'',2:' get',3:' set'}.get(t['kind'],''))
        for s in a.scripts:
            for t in s['traits']:
                if 'method' in t: named[t['method']] = ('<script>', a.mn(t['name']))
        for mi, m in enumerate(a.methods):
            if not m['body']: continue
            cn, mn_ = named.get(mi, ('?', 'anon%d' % mi))
            out.write('### %s :: %s  [%s] (%s)\n' % (cn, mn_, rel, ', '.join(a.mn(x) for x in m['params'])))
            try:
                for at, op, arg in disasm(a, m['body']):
                    if op in ('getlocal0','pushscope','returnvoid','pop','getlocal1','getlocal2','getlocal3'): continue
                    out.write('  %s %s\n' % (op, '' if arg is None else repr(arg) if isinstance(arg,str) and op=='pushstring' else arg))
            except Exception as e:
                out.write('  !! %s\n' % e)
