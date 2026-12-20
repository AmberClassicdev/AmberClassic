import sys, json, os, lupa.lua51 as L
def to_py(v, depth=0, seen=None):
    if depth>40: return "<deep>"
    if lupa.lua51.lua_type(v)=='table':
        keys=list(v.keys())
        if keys and all(isinstance(k,int) for k in keys):
            return [to_py(v[k],depth+1) for k in sorted(keys)]
        return {str(k):to_py(v[k],depth+1) for k in keys}
    if lupa.lua51.lua_type(v)=='function': return "<fn>"
    return v
import lupa
from conv import conv
def load(path):
    rt=L.LuaRuntime(unpack_returned_tuples=True, encoding='latin-1')
    g=rt.globals()
    before=set(g.keys())
    raw=open(path,'rb').read()
    # A .luaobj is 4-byte size_t bytecode (converted); a written 150 script (150/scripts) is Lua source.
    data=conv(raw) if raw[:4]==b'\x1bLua' else raw.decode('latin-1')
    r=rt.eval("function(s) local f,e=loadstring(s); if not f then return e end; setmetatable(_G,{__index=function(t,k) return k end}); f(); setmetatable(_G,nil); return nil end")(data)
    if r is not None: raise Exception(str(r))
    out={}
    for k in g.keys():
        if k in before: continue
        out[str(k)]=to_py(g[k])
    return out
if __name__=="__main__":
    src,dst=sys.argv[1],sys.argv[2]
    os.makedirs(dst,exist_ok=True)
    ok=bad=0
    for n in sorted(os.listdir(src)):
        if not n.lower().endswith(('.luaobj','.lua')): continue
        try:
            d=load(os.path.join(src,n)); json.dump(d,open(os.path.join(dst,n.rsplit('.',1)[0]+'.json'),'w'),indent=1,default=str); ok+=1
        except Exception as e:
            bad+=1; print("ERR",n,e)
    print("ok",ok,"bad",bad)
