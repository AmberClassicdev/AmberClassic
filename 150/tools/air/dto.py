import sys, glob, os, re, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from swfabc import *
def load(root):
    files = sorted(glob.glob(root + '/**/*.dat', recursive=True)) + sorted(glob.glob(root + '/**/*.swf', recursive=True))
    cls = {}
    for p in files:
        try: abcs = load_all([p])
        except Exception: continue
        for _, a in abcs:
            for i, name, ins, c in classes(a):
                f = {}; ext = False
                for t in ins['traits']:
                    nm = a.mn(t['name'])
                    q = a.mns[t['name']]
                    if q[0] == 'Q' and not (a.nss[q[1]][0] == 0x16 and not a.ns(q[1])):
                        if not nm.endswith('readExternal'): continue
                    if '::' in nm and not nm.startswith('http'): pass
                    if t['kind'] == 0: f[nm] = a.mn(t['type']) + '|rw'
                    elif t['kind'] in (2,):
                        m = a.methods[t['method']]; f[nm] = (f[nm] if nm in f else a.mn(m['ret']) + '|r')
                    elif t['kind'] == 3:
                        m = a.methods[t['method']]; f[nm] = (f[nm].split('|')[0] if nm in f else (a.mn(m['params'][0]) if m['params'] else '*')) + '|rw'
                    elif t['kind'] == 1 and nm.endswith('readExternal'): ext = True
                cls[name] = {'super': a.mn(ins['super']), 'ifaces': [a.mn(x) for x in ins['ifaces']], 'fields': f, 'ext': ext, 'file': os.path.relpath(p, root)}
    return cls
def aliases(dis):
    res = {}; prev = []
    for line in open(dis):
        s = line.strip(); prev.append(s); prev = prev[-8:]
        if s.startswith('callproperty flash.net::registerClassAlias') or s.startswith('callpropvoid flash.net::registerClassAlias'):
            al = [x for x in prev if x.startswith("pushstring '")]
            cl = [x for x in prev if x.startswith('getproperty ') or x.startswith('getlex ')]
            if al and cl: res[al[-1][12:-1]] = cl[-1].split(' ',1)[1]
    return res
def lineage(cls, name):
    # The superclasses (nearest first) and every interface the class or a superclass implements, interfaces' own parents included.
    supers, ifaces, n, seen = [], set(), name, 0
    while n in cls and seen < 20:
        todo = list(cls[n]['ifaces'])
        while todo:
            i = todo.pop()
            if i not in ifaces: ifaces.add(i); todo += cls.get(i, {}).get('ifaces', [])
        n = cls[n]['super']; seen += 1
        if n and n != '*': supers.append(n)
    return supers, sorted(ifaces)
def allfields(cls, name):
    out = {}; n = name; seen = 0
    while n in cls and seen < 20:
        for k, v in cls[n]['fields'].items():
            # Flex names the backing setter of a [Bindable] property _<digits><name>: not a field of the wire. Other public names that
            # begin with an underscore are real fields (ActiveBoosts in 1.70).
            if re.match(r'_\d', k.split('::')[-1]) or '::' in k and not k.startswith('mx.') and 'private' in k: continue
            out.setdefault(k.split('::')[-1], v)
        n = cls[n]['super']; seen += 1
    return out
# Usage: python3 dto.py <AIR client folder> <disassembly from disall.py> <output.json>
# Writes, per class alias the client registers, the class, whether it is IExternalizable, the fields AMF can set (name: type)
# and the getter-only ones. air170-classes.json is this output for the 1.70 client.
root, dis, outp = sys.argv[1:4]
cls = load(root); al = aliases(dis)
res = {}
for a, c in al.items():
    if not re.match(r'^[A-Za-z_]', a) or c not in cls: continue
    fields = allfields(cls, c)
    short = lambda t: t.split('|')[0].split('::')[-1].split(':')[-1]
    res[a] = {'class': c, 'externalizable': cls[c]['ext'],
              'fields': {k: short(v) for k, v in sorted(fields.items()) if v.endswith('|rw')},
              'readOnly': sorted(k for k, v in fields.items() if v.endswith('|r')),
              'supers': [short(x) for x in lineage(cls, c)[0]], 'interfaces': [short(x) for x in lineage(cls, c)[1]]}
json.dump(res, open(outp, 'w'), indent=1, sort_keys=True)
print(len(al), 'aliases,', len(res), 'written')
