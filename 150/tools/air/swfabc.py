"""Minimal SWF/ABC reader: classes, traits, metadata and a method disassembly (strings and names only)."""
import struct, zlib, sys, json, os

def read_swf(path):
    b = open(path, 'rb').read()
    sig = b[:3]
    if sig == b'CWS':
        body = zlib.decompress(b[8:])
    elif sig == b'FWS':
        body = b[8:]
    else:
        raise ValueError('not swf ' + path)
    nbits = body[0] >> 3
    rect = (5 + 4 * nbits + 7) // 8
    p = rect + 4
    tags = []
    while p < len(body):
        h = struct.unpack_from('<H', body, p); p += 2
        code, ln = h[0] >> 6, h[0] & 0x3f
        if ln == 0x3f:
            ln = struct.unpack_from('<I', body, p)[0]; p += 4
        tags.append((code, body[p:p + ln])); p += ln
        if code == 0: break
    return tags

class R:
    def __init__(s, b, p=0): s.b = b; s.p = p
    def u8(s): v = s.b[s.p]; s.p += 1; return v
    def u16(s): v = struct.unpack_from('<H', s.b, s.p)[0]; s.p += 2; return v
    def s24(s):
        v = s.b[s.p] | s.b[s.p+1] << 8 | s.b[s.p+2] << 16; s.p += 3
        return v - (1 << 24) if v & 0x800000 else v
    def u30(s):
        r = 0; sh = 0
        while True:
            c = s.b[s.p]; s.p += 1
            r |= (c & 0x7f) << sh; sh += 7
            if not c & 0x80 or sh >= 35: break
        return r & 0xffffffff
    def s32(s):
        v = s.u30()
        return v - (1 << 32) if v & 0x80000000 else v
    def d64(s): v = struct.unpack_from('<d', s.b, s.p)[0]; s.p += 8; return v

class ABC:
    def __init__(s, data):
        r = R(data); s.r = r
        r.u16(); r.u16()
        n = r.u30(); s.ints = [0] + [r.s32() for _ in range(max(0, n - 1))]
        n = r.u30(); s.uints = [0] + [r.u30() for _ in range(max(0, n - 1))]
        n = r.u30(); s.dbls = [0] + [r.d64() for _ in range(max(0, n - 1))]
        n = r.u30(); s.strs = [None]
        for _ in range(max(0, n - 1)):
            l = r.u30(); s.strs.append(data[r.p:r.p + l].decode('utf8', 'replace')); r.p += l
        n = r.u30(); s.nss = [(0, None)] + [(r.u8(), r.u30()) for _ in range(max(0, n - 1))]
        n = r.u30(); s.nssets = [[]]
        for _ in range(max(0, n - 1)):
            c = r.u30(); s.nssets.append([r.u30() for _ in range(c)])
        n = r.u30(); s.mns = [None]
        for _ in range(max(0, n - 1)):
            k = r.u8()
            if k in (0x07, 0x0D): s.mns.append(('Q', r.u30(), r.u30()))
            elif k in (0x0F, 0x10): s.mns.append(('RTQ', r.u30()))
            elif k in (0x11, 0x12): s.mns.append(('RTQL',))
            elif k in (0x09, 0x0E): nm = r.u30(); s.mns.append(('M', nm, r.u30()))
            elif k in (0x1B, 0x1C): s.mns.append(('ML', r.u30()))
            elif k == 0x1D:
                q = r.u30(); c = r.u30(); s.mns.append(('T', q, [r.u30() for _ in range(c)]))
            else: raise ValueError('mn kind %x' % k)
        n = r.u30(); s.methods = []
        for _ in range(n):
            pc = r.u30(); rt = r.u30(); pt = [r.u30() for _ in range(pc)]; nm = r.u30(); fl = r.u8()
            if fl & 0x08:
                oc = r.u30()
                for _ in range(oc): r.u30(); r.u8()
            pn = []
            if fl & 0x80: pn = [r.u30() for _ in range(pc)]
            s.methods.append({'params': pt, 'ret': rt, 'pnames': pn, 'name': nm, 'body': None})
        n = r.u30(); s.metas = []
        for _ in range(n):
            nm = r.u30(); c = r.u30(); ks = [r.u30() for _ in range(c)]; vs = [r.u30() for _ in range(c)]
            s.metas.append((s.strs[nm], [(s.strs[k] if k else None, s.strs[v]) for k, v in zip(ks, vs)]))
        n = r.u30(); s.insts = []
        for _ in range(n):
            nm = r.u30(); sup = r.u30(); fl = r.u8()
            if fl & 0x08: r.u30()
            ic = r.u30(); itf = [r.u30() for _ in range(ic)]
            iinit = r.u30(); tr = s.traits()
            s.insts.append({'name': nm, 'super': sup, 'ifaces': itf, 'iinit': iinit, 'traits': tr, 'flags': fl})
        s.classes = []
        for _ in range(n):
            ci = r.u30(); s.classes.append({'cinit': ci, 'traits': s.traits()})
        n = r.u30(); s.scripts = []
        for _ in range(n):
            si = r.u30(); s.scripts.append({'init': si, 'traits': s.traits()})
        n = r.u30()
        for _ in range(n):
            m = r.u30(); r.u30(); r.u30(); r.u30(); r.u30()
            cl = r.u30(); code = data[r.p:r.p + cl]; r.p += cl
            ec = r.u30()
            for _ in range(ec): r.u30(); r.u30(); r.u30(); r.u30(); r.u30()
            tr = s.traits()
            s.methods[m]['body'] = code

    def traits(s):
        r = s.r; out = []
        for _ in range(r.u30()):
            nm = r.u30(); kb = r.u8(); k = kb & 0xf; t = {'name': nm, 'kind': k}
            if k in (0, 6):
                t['slot'] = r.u30(); t['type'] = r.u30(); vi = r.u30(); t['vindex'] = vi
                if vi: t['vkind'] = r.u8()
            elif k in (1, 2, 3):
                r.u30(); t['method'] = r.u30()
            elif k == 4:
                r.u30(); t['cls'] = r.u30()
            elif k == 5:
                r.u30(); t['method'] = r.u30()
            if kb & 0x40:
                t['meta'] = [r.u30() for _ in range(r.u30())]
            out.append(t)
        return out

    def ns(s, i):
        k, n = s.nss[i]; return s.strs[n] if n else ''
    def mn(s, i):
        if not i: return '*'
        m = s.mns[i]
        if m[0] == 'Q':
            ns = s.ns(m[1]); nm = s.strs[m[2]] or ''
            return (ns + '::' + nm) if ns and s.nss[m[1]][0] in (0x16, 0x08) else nm
        if m[0] == 'M': return s.strs[m[1]] or ''
        if m[0] == 'RTQ': return s.strs[m[1]] or ''
        if m[0] == 'T': return s.mn(m[1]) + '.<' + ','.join(s.mn(x) for x in m[2]) + '>'
        return '?'
    def short(s, i):
        if not i: return '*'
        m = s.mns[i]
        if m[0] in ('Q', 'M', 'RTQ'): return s.strs[m[1] if m[0] != 'Q' else m[2]] or ''
        return s.mn(i)

# opcode -> operand format
OPS = {}
def _o(codes, fmt):
    for c in codes: OPS[c] = fmt
_o([0x01,0x02,0x03,0x07,0x09,0x1c,0x1d,0x1e,0x1f,0x20,0x21,0x23,0x26,0x27,0x28,0x29,0x2a,0x2b,0x30,0x35,0x36,0x37,0x38,0x39,0x3a,0x3b,0x3c,0x3d,0x3e,0x47,0x48,0x50,0x51,0x52,0x57,0x64,0x70,0x71,0x72,0x73,0x74,0x75,0x76,0x77,0x78,0x81,0x82,0x83,0x84,0x85,0x87,0x88,0x89,0x90,0x91,0x93,0x95,0x96,0x97,0xa0,0xa1,0xa2,0xa3,0xa4,0xa5,0xa6,0xa7,0xa8,0xa9,0xaa,0xab,0xac,0xad,0xae,0xaf,0xb0,0xb1,0xb3,0xb4,0xc0,0xc1,0xc4,0xc5,0xc6,0xc7,0xd0,0xd1,0xd2,0xd3,0xd4,0xd5,0xd6,0xd7,0xf3], '')
_o([0x04,0x05,0x59,0x5d,0x5e,0x5f,0x60,0x61,0x66,0x68,0x6a,0x80,0x86,0xb2], 'm')
_o([0x45,0x46,0x4a,0x4c,0x4e,0x4f], 'ma')
_o([0x06,0x2c,0xf1], 's')
_o(list(range(0x0c,0x1b)), 'j')
_o([0x08,0x25,0x2d,0x2e,0x2f,0x31,0x40,0x41,0x42,0x49,0x53,0x55,0x56,0x58,0x5a,0x62,0x63,0x67,0x6c,0x6d,0x6e,0x6f,0x92,0x94,0xc2,0xc3,0xf0,0xf2], 'u')
_o([0x24,0x65], 'b')
_o([0x32,0x43,0x44], 'uu')

NAMES = {0x2c:'pushstring',0x60:'getlex',0x66:'getproperty',0x61:'setproperty',0x68:'initproperty',0x46:'callproperty',0x4f:'callpropvoid',0x4a:'constructprop',0x5d:'findpropstrict',0x5e:'findproperty',0x4c:'callproplex',0x80:'coerce',0x86:'astype',0x24:'pushbyte',0x25:'pushshort',0x2d:'pushint',0x26:'pushtrue',0x27:'pushfalse',0x20:'pushnull',0x45:'callsuper',0x4e:'callsupervoid',0x49:'constructsuper',0x55:'newobject',0x56:'newarray',0x40:'newfunction',0xd0:'getlocal0',0xd1:'getlocal1',0xd2:'getlocal2',0xd3:'getlocal3',0x62:'getlocal',0x47:'returnvoid',0x48:'returnvalue',0x30:'pushscope',0x13:'ifeq',0x14:'ifne',0x11:'iftrue',0x12:'iffalse',0x10:'jump',0x1b:'lookupswitch',0xa0:'add',0x29:'pop'}

def disasm(abc, code):
    r = R(code); out = []
    while r.p < len(code):
        at = r.p; op = r.u8()
        if op == 0x1b:
            d = r.s24(); c = r.u30(); [r.s24() for _ in range(c + 1)]; out.append((at, 'lookupswitch', c)); continue
        if op == 0xef:
            r.u8(); r.u30(); r.u8(); r.u30(); continue
        f = OPS.get(op)
        if f is None:
            out.append((at, 'op%02x?' % op, None)); break
        nm = NAMES.get(op, 'op%02x' % op)
        if f == '': out.append((at, nm, None))
        elif f == 'm': out.append((at, nm, abc.mn(r.u30())))
        elif f == 'ma': m = r.u30(); a = r.u30(); out.append((at, nm, '%s(%d)' % (abc.mn(m), a)))
        elif f == 's':
            v = abc.strs[r.u30()]
            if op == 0xf1: continue
            out.append((at, nm, v))
        elif f == 'j': out.append((at, nm, r.s24()))
        elif f == 'u':
            v = r.u30()
            if op == 0x2d: v = abc.ints[v]
            if op == 0xf0: continue
            out.append((at, nm, v))
        elif f == 'b': out.append((at, nm, r.u8()))
        elif f == 'uu': out.append((at, nm, (r.u30(), r.u30())))
    return out

def load_all(paths):
    abcs = []
    for p in paths:
        for code, data in read_swf(p):
            if code == 82:
                i = data.index(b'\0', 4) + 1
                abcs.append((p, ABC(data[i:])))
            elif code == 72:
                abcs.append((p, ABC(data)))
    return abcs

def classes(abc):
    for i, ins in enumerate(abc.insts):
        yield i, abc.mn(ins['name']), ins, abc.classes[i]
