"""Pose les 4 fichiers du serveur de partie dans une app Amberline 132 Linux (en root).
usage: poser-serveur.py <dossier app> <dossier des 4 fichiers> <identite de build> <commit complet>
Chaque fichier est pose par renommage. Les empreintes de server/BUILD.json, app/BUILD.json et app/SHA256SUMS sont mises a jour.
L'en-tete de app/BUILD.json ne change pas : la plateforme et l'outil joueur restent ceux du build d'avant."""
import datetime, hashlib, json, os, shutil, sys
app, new, identity, commit = sys.argv[1:]
NAMES = ["Amberline.dll", "Amberline.Server.dll", "Amberline.pdb", "Amberline.Server.pdb"]
sha = lambda path: hashlib.sha256(open(path, "rb").read()).hexdigest()
def put(data, target):
    old = os.stat(target)
    with open(target + ".next", "wb") as out: out.write(data)
    os.chmod(target + ".next", old.st_mode & 0o7777); os.chown(target + ".next", old.st_uid, old.st_gid)
    os.replace(target + ".next", target)
def load(path):
    with open(path, encoding="utf-8-sig") as source: return json.load(source)
server_json, app_json, sums = (os.path.join(app, p) for p in ("server/BUILD.json", "BUILD.json", "SHA256SUMS"))
server, whole = load(server_json), load(app_json)
def entry(build, path):
    found = [f for f in build["files"] if f["path"].replace("\\", "/") == path]
    assert len(found) == 1, (path, len(found))
    return found[0]
def note(item, path):
    upper = item["sha256"].isupper(); value = sha(path)
    item["sha256"] = value.upper() if upper else value
    if "bytes" in item: item["bytes"] = os.path.getsize(path)
# Tout est controle avant la premiere copie.
for name in NAMES: entry(server, name); entry(whole, "server/" + name); assert os.path.getsize(os.path.join(new, name)) > 0
entry(whole, "server/BUILD.json")
lines = open(sums, encoding="utf-8").read().splitlines()
for path in ["server/" + n for n in NAMES] + ["server/BUILD.json"]: assert sum(l[66:] == path for l in lines) == 1, path
for name in NAMES:
    target = os.path.join(app, "server", name)
    put(open(os.path.join(new, name), "rb").read(), target)
    assert sha(target) == sha(os.path.join(new, name)); note(entry(server, name), target); note(entry(whole, "server/" + name), target)
for key, value in (("buildIdentity", identity), ("sourceCommit", commit), ("builtAtUtc", datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"))):
    if key in server: server[key] = value
put(json.dumps(server, indent=2).encode(), server_json); note(entry(whole, "server/BUILD.json"), server_json)
changed = {"server/" + n for n in NAMES} | {"server/BUILD.json"}
put(("\n".join(f"{sha(os.path.join(app, l[66:]))}  {l[66:]}" if l[66:] in changed else l for l in lines) + "\n").encode(), sums)
put(json.dumps(whole, indent=2).encode(), app_json)
bad = [f["path"] for f in whole["files"] if sha(os.path.join(app, f["path"])) != f["sha256"].lower()]
bad += [l[66:] for l in open(sums) .read().splitlines() if sha(os.path.join(app, l[66:])) != l[:64]]
print("pose:", ", ".join(NAMES), "| ecarts:", bad)
sys.exit(1 if bad else 0)
