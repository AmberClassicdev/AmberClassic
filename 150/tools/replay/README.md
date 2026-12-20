# Replays Riot du 150

Vrai trafic du serveur Riot en 1.0.0.150 (et 1.0.0.151, même protocole), tiré des replays LoLReplay d'archive.org.
Source, format et liste des replays : `/mnt/project-files/150/replays/LISEZMOI.md` ; replays 151 : `/mnt/project-files/150/replays/151/CHAMPIONS.md`.

- `lrf150.py <replay.lrf> <sortie.jsonl.gz>` : décode un .lrf (QuickLZ, ENet + Blowfish pour un replay joueur ; chunks spectateur). Demande `pycryptodome`.
- `towire.py <sortie.jsonl.gz> <fichier.wire>` : au format wire (celui de trace150.wire et de `match --wire150`), lots 0xFF ouverts, images clés du spectateur retirées.
- `unbatch.py` : ouverture des lots 0xFF.
- `spellcompare.py` : sort par sort, ce que Riot envoie (effets, buffs, missiles, animations, délai après le lancement) contre une trace de notre serveur :
  `GAME_DATA_ROOT=/tmp/lol150/files python3 spellcompare.py --riot 150_*.wire 1501_*.wire --riot151 1.0.0.151_*.wire --ours %TEMP%/trace150.wire --champion Elise --out elise.md`
  Les fichiers 151 sont à part (`--riot151`) : une ligne vue seulement en 151 est marquée « vu seulement en 151 », MANQUE/EN TROP ne se jugent que sur le 150, et les notes 1.0.0.151 du champion (changements, nouveaux skins) sont recopiées en tête. Les changements 151 des objets et du reste ne sont pas recopiés.
  Le fichier wire de `../protocol/wirecheck.py` passe aussi : `wirecheck.py <wire Riot>` contrôle nos règles de tailles contre Riot.

Limites : un replay joueur ne voit que ce que voyait le joueur (CastSpellAns seulement pour son champion) ; le 151 a des changements de jeu (Zed, équilibrage) à recouper avec les notes de patch ; un nom inconnu des listes du client reste en 0x........ .
