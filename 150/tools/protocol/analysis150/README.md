# Analyse 132 -> 150 (étape 1, protocole)

Scripts de travail utilisés pour comparer `League of Legends.exe` 1.0.0.132 et 1.0.0.150
(exe récupérés sur archive.org, voir `../../archive`). Ils attendent les exe dans
`/tmp/p150/lol132.exe` et `/tmp/p150/lol150.exe` et écrivent leurs fichiers dans `/tmp/w`.

- `funcs.py` : désassemblage linéaire de `.text` (ins132.pkl / ins150.pkl).
- `rtti.py`, `onr3.py`, `onrh.py` : opcodes exacts par nom via `OnNetworkRegister<PKT_X_s>` et leurs handlers.
- `cases2.py`, `align2.py` : switch des paquets « monde » et alignement 132 -> 150.
- `sends2.py`, `wr2.py` : paquets envoyés par le client (C2S), tailles.
- `trace.py`, `cmpall.py` : champs lus par chaque handler, différences 132/150 (`out/cmpall.txt`).
- `tab.py` : tables de réplication (CReplInfo32::AddVar) par classe et par ensemble.
- `hd.py`, `brief.py`, `lin.py`, `view.py` : lecture d'un handler.

Résultats bruts dans `out/`. Le rapport est `../PROTOCOL-150.md`.
