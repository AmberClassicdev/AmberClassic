import sys,gzip,json;import os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)));from unbatch import unbatch
src,dst=sys.argv[1],sys.argv[2]
with gzip.open(src,'rt') as r, open(dst,'w') as w:
    h=json.loads(next(r)); spec=h['header'].get('spectatorMode')
    for l in r:
        p=json.loads(l)
        if 'hex' not in p: continue
        # Spectator keyframes repeat the whole state (buffs, heroes...): keep the chunks only.
        if spec and str(p.get('src','')).startswith('keyframe'): continue
        b=bytes.fromhex(p['hex']); t=p['t'] if spec else p['t']/1000
        try: qs=unbatch(b) if (not spec and b and b[0]==0xff and p['ch']==3) else [b]
        except Exception: qs=[b]
        for q in qs: w.write(f"{t:.3f} 0 {p['ch']} riot {len(q)} {q.hex()}\n")
