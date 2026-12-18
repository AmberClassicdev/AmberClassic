"""align.py : align the 132 and 150 world-switch opcodes.
Signature of a handler = strings, small immediates and string-signatures of callees up to depth 2.
Monotonic DP alignment (enum order is kept, with insertions and deletions)."""
import json, struct, re, sys, pefile, capstone

md = capstone.Cs(capstone.CS_ARCH_X86, capstone.CS_MODE_32)


class Exe:
    def __init__(self, path):
        pe = pefile.PE(path, fast_load=True)
        self.base = pe.OPTIONAL_HEADER.ImageBase
        self.img = pe.get_memory_mapped_image()
        self.cache = {}

    def cstr(self, va):
        o = va - self.base
        if not (0 <= o < len(self.img)):
            return None
        e = self.img.find(b'\0', o, o + 200)
        s = self.img[o:e]
        if len(s) >= 4 and all(32 <= c < 127 or c in (9, 10) for c in s):
            return s.decode()
        return None

    def func(self, va, limit=400):
        """strings, immediates, callees of a function (linear until ret)."""
        if va in self.cache:
            return self.cache[va]
        o = va - self.base
        strings, imms, calls = set(), set(), []
        if 0 <= o < len(self.img):
            n = 0
            for i in md.disasm(self.img[o:o + 4000], va):
                n += 1
                if i.mnemonic == 'call':
                    try:
                        calls.append(int(i.op_str, 16))
                    except ValueError:
                        pass
                for h in re.findall(r'0x[0-9a-f]+', i.op_str):
                    v = int(h, 16)
                    s = self.cstr(v)
                    if s:
                        strings.add(s)
                    elif v < 0x4000 and i.mnemonic in ('push', 'cmp', 'mov') and '[' not in i.op_str.split(',')[-1]:
                        imms.add(v)
                if i.mnemonic == 'ret' or n >= limit:
                    break
        r = (strings, imms, calls)
        self.cache[va] = r
        return r

    def sig(self, va, depth=2):
        feats = set()
        seen = set()

        def walk(v, d, tag):
            if v in seen:
                return
            seen.add(v)
            s, im, calls = self.func(v, 120 if d == depth else 400)
            feats.update(f'{tag}s:{x}' for x in s)
            if d == depth:
                feats.update(f'i:{x}' for x in im)
            feats.add(f'{tag}ncall:{min(len(calls), 20)}')
            if d > 0:
                for c in calls[:25]:
                    walk(c, d - 1, tag + 'c')
        walk(va, depth, '')
        return feats


def jac(a, b):
    if not a and not b:
        return 0
    return len(a & b) / len(a | b)


e1, e2 = Exe('/tmp/p150/lol132.exe'), Exe('/tmp/p150/lol150.exe')
c1, c2 = json.load(open('/tmp/p150/c132.json')), json.load(open('/tmp/p150/c150.json'))
o1 = sorted(int(k) for k in c1)
o2 = sorted(int(k) for k in c2)
s1 = {o: e1.sig(c1[str(o)]['handler']) for o in o1}
s2 = {o: e2.sig(c2[str(o)]['handler']) for o in o2}
S = [[jac(s1[a], s2[b]) for b in o2] for a in o1]
n, m = len(o1), len(o2)
GAP = 0.0
dp = [[0.0] * (m + 1) for _ in range(n + 1)]
bt = [[None] * (m + 1) for _ in range(n + 1)]
for i in range(n + 1):
    for j in range(m + 1):
        if i == 0 and j == 0:
            continue
        best, arg = -1, None
        if i and j and dp[i-1][j-1] + S[i-1][j-1] - 0.15 > best:
            best, arg = dp[i-1][j-1] + S[i-1][j-1] - 0.15, 'd'
        if i and dp[i-1][j] + GAP > best:
            best, arg = dp[i-1][j] + GAP, 'u'
        if j and dp[i][j-1] + GAP > best:
            best, arg = dp[i][j-1] + GAP, 'l'
        dp[i][j], bt[i][j] = best, arg
i, j, pairs = n, m, []
while i or j:
    a = bt[i][j]
    if a == 'd':
        pairs.append((o1[i-1], o2[j-1], S[i-1][j-1])); i -= 1; j -= 1
    elif a == 'u':
        pairs.append((o1[i-1], None, 0)); i -= 1
    else:
        pairs.append((None, o2[j-1], 0)); j -= 1
pairs.reverse()
json.dump(pairs, open('/tmp/p150/align.json', 'w'))
for a, b, s in pairs:
    # best global match for comparison
    ga = ''
    if a is not None:
        k = max(range(m), key=lambda x: S[o1.index(a)][x])
        ga = f'best=0x{o2[k]:02X}({S[o1.index(a)][k]:.2f})'
    print(f"{'0x%02X' % a if a is not None else '  -  '} -> {'0x%02X' % b if b is not None else '  -  '}  {s:.2f}  {ga}")
