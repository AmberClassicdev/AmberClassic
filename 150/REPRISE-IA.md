# Reprise du travail sur le 150 (note pour une autre IA)

Écrite le 20/12/2026 au soir. Elle suppose que tu n'as accès ni à la mémoire du projet ni aux conversations précédentes. Tout ce qui
est utile est ici ou dans les fichiers cités. Quand une information date, vérifie-la avant de t'y fier (`git log`, `git status`, les PR).

## 1. But du projet

Faire tourner le client de League of Legends **1.0.0.150** (jeu, client AIR 1.70, octobre 2012) sur un serveur Amberline, à côté du
serveur 132 qui reste intact. Le code est dans `150/` du dépôt `amberclassicdev/amberclassic`, sur la branche `port/150`.
Le 132 vit dans `132/`, le code commun dans `host/`.

Où on en est : la 0.1.20 est sortie et tourne sur le VPS (connexion, salon, partie). Une 0.1.21 est en préparation (voir le point 3).

## 2. Règles permanentes du propriétaire du projet

À respecter sans les rediscuter.

1. **Fidélité 1:1 au serveur Riot 150.** Le 150 doit se comporter comme l'original, partout : sorts, effets, paquets, ordre des
   paquets, valeurs. Si une source manque, on **signale** au lieu d'inventer. Pour une question mineure sans source, on tranche
   soi-même et on le dit.
2. **Le 151 est écarté.** Le 151 a ajouté des choses qu'on ne veut pas dans le 150 (Zed, équilibrage, etc.). Une donnée vue seulement
   dans un replay 151 est recoupée avec les notes de patch 151 et écartée si c'est un ajout du 151. Les replays 151 et 152 servent
   surtout à confirmer des formats de paquets.
3. **Les bugs de Riot restent**, y compris ceux qui montraient moins d'effets que prévu à cause d'une faute de nom. Exception : un
   effet « issu d'un bug / erreur de Riot » qui ne s'affichait pas à cause d'une faute de nom est, lui, affiché. En cas de doute entre
   « comportement Riot 150 » et « correction ajoutée plus tard par Amber », le comportement Riot 150 gagne.
4. **Ce qui n'est pas du 150 est retiré** (ajouts Amber du 132, copies du 126, etc.). Exceptions voulues par le propriétaire : les
   robots (cerveaux Amber du 132). Le practice tool a aussi été une exception, mais il a été **retiré du build** le 20/12 (PR 45) :
   ne pas le remettre sans nouvelle demande.
5. **Interdits : `host/` et la branche `live/0.1.18-bots`.** `host/` est partagé avec le 132 : ne pas le modifier. Pour changer un
   comportement commun, on copie le fichier dans `150/src/...` et on exclut l'original par un `Compile Remove` dans le `.csproj`
   du 150 (c'est ce que font déjà de nombreux fichiers). Ne jamais travailler sur `live/0.1.18-bots`.
6. **Inspiration sans copie.** Pour les sorts, autels et mécaniques, on peut s'inspirer du code public RiotZed 4.17, mais sans le copier :
   on écrit des scripts propres qui tournent nativement sur le 150.
7. **Pas de rustines.** Une cause trouvée vaut mieux qu'un contournement. Les écarts de format 132 → 150 se sont déjà montrés
   sournois (par exemple un nom haché avec `.troy` en 150) : vérifier contre l'exe 150 ou contre le trafic Riot.
8. **Rendre compte souvent, honnêtement, en phrases courtes.** Dire ce qui est vérifié et ce qui ne l'est pas. Une chose jamais lancée
   sur le vrai client doit être dite telle quelle. Style : français simple, neutre, sans emojis ni formules creuses.
9. **Tests : ciblés.** Pas de suite complète à chaque changement : tests ciblés + comparaison aux replays. La suite complète et
   `wirecheck` se lancent une fois, au moment de construire une version.
10. **Économiser les jetons.** Peu de tâches en parallèle.

## 3. État au 20/12/2026, soir

### En jeu sur le VPS
- 0.1.20 installée dans `C:\Amberline 150`, plus un « hotfix build 1 » posé le 20/12 vers 23h25 (heure de Paris) : PR 30-31, 33-37,
  39-55. Retour arrière : `C:\amber-lab\150-sauvegarde-hotfix-serveur\REVENIR.ps1`.
- Décision : plus de hotfix. Le « build 2 » n'est pas posé. Une vraie **0.1.21** contiendra tout, y compris le réseau revu, et sera
  déployée une fois que le propriétaire aura éteint le serveur.

### Contenu prévu de la 0.1.21
Les PR 30 à 64 vers `port/150` (aucune n'est fusionnée), dont : mots de passe « Rester connecté » (61), replays (60), Hecarim E (62),
saut de Rengar (63), menu des robots (64), langue (32), DXVK (38), Vilemaw (57), robots (56). Le travail réseau (voir ci-dessous) s'y
ajoute.

### Branches
- `port/150` : la ligne de référence. Tête vue à l'écriture : `0522dcd9`.
- PR 30 à 64 : ouvertes vers `port/150`, **non fusionnées**. Liste : `gh api 'repos/amberclassicdev/amberclassic/pulls?state=open&per_page=100'`.
  La PR 45 retire le practice tool ; la 61 retire le raccourci « Switch account ».
- `claude/project-thread-gffc95` : branche d'intégration. Elle contient déjà les PR 30-59 (build 1 du hotfix = PR 30-31, 33-37,
  39-55 ; PR 32 et 38 touchent l'appli joueur et ne sont pas dans le hotfix). On y ajoute 60 à 64 et le réseau pour faire la 0.1.21.
- Ne pas fusionner dans `port/150` sans accord du propriétaire.
- Les sessions automatiques reçoivent un 403 pour créer une release GitHub ou pousser un tag : c'est le propriétaire qui publie.

### Chantier réseau (le plus délicat)
- Le client 150 recale l'unité sur le premier point de chaque trajet puis glisse (jusqu'à 2,25x). Un écart de 100 ou plus se voit comme
  une téléportation.
- Chez Riot 150 (4 parties joueur) : environ 0,3 recalage par minute pour un champion qui marche, 9 pour les sbires, 58 à 69 paquets/s,
  32 à 35 commandes ENet/s.
- Correctif codé, pas poussé : renvoyer le trajet dès que l'écart dépasse 40. Mesuré sur un banc : champions 0,83 → 0,08 par minute,
  sbires 15 → 0, coût environ 1 Ko/s. Réglage « trajets fiables » côté serveur, éteint par défaut (`AMBERLINE_RELIABLE_ROUTES=1`).
- Tri d'ENet (« throttle ») : réel, contrairement à la première note du 20/12, qui n'essayait que des blocages réguliers. Au banc, un ping
  qui monte de 18 à 60 ms faisait jeter par le serveur presque tous les trajets (0x5E) et la réplication (0xC1) pendant 3 à 9 s. Corrigé le
  21/12 (`2b89568f`, `amberline_enet_bridge.c`) : la correction est dans `amberline_enet.dll`, retour avec `AMBERLINE_ENET_THROTTLE=1`.
  Il n'est pas prouvé que ce tri explique les téléportations vues en partie, et rien n'a été vérifié avec un vrai client.
- L'autre voie de tri, `enet_host_bandwidth_throttle`, ne s'ouvre que si le client annonce une bande passante limitée. Le client 150 annonce 0
  dans les deux sens (lu dans l'exe : appel 0x7b2b45, hôte créé en 0x986fe0, connexion en 0x986d90), donc elle reste fermée.
- Riot ne jetait pas ces paquets : sur 5 replays joueur (150 et 1501), la règle d'ENet en aurait jeté 1 900 à 3 500 selon le ping supposé, il en
  manque 49 à 60 à ces moments-là. Scripts : `/mnt/project-files/150/notes/reseau/enet-tri/`.
- Joueur qui perd des paquets (27/12) : `amberline_enet_bridge.c` lui envoie ses paquets de jeu une seconde fois 20 ms plus tard, dès que 3 %
  des messages fiables ont dû être renvoyés sur 5 s, et arrête après 60 s sous 0,5 %. Le client 150 ignore le double (lu dans l'exe : 0x7b1440 et
  0x7ad390 pour les fiables, 0x7b1310 pour les non séquencés). `AMBERLINE_ENET_ECHO=0` coupe, `=2` force pour tous ; `echoes_total` dans
  `connection.health`. Seulement serveur vers joueur : les pertes des clics du joueur vers le serveur restent.
- Coupure d'un joueur silencieux : le client 150 attend 15 s (`Game.cfg`, `[Reconnect] NetworkTimeOutMin` et `NetworkTimeOutMax`, lus en 0x822b28,
  appliqués en 0x7b1e85 et 0x7b1ea7). ENet coupait après 5 s au moins (8 à 9 s au banc) ; `enet.h` (`ENET_PEER_TIMEOUT_MINIMUM`) est à 15 s. C'est
  dans la bibliothèque native : la reconstruire pour l'avoir. Test : `EnetSilenceChecks150.cs`.
- À revérifier sur les replays 150 : horloge 0xCA toutes les 10 s, 0x7A sur le canal 2, groupes de 745 au plus, allocations de vision.
- Document réseau autonome : `/mnt/project-files/150/notes/reseau/TROUVAILLES-RESEAU.md` (s'il existe encore, voir le point 7).
- Lenteur des pas sur le VPS (16-18 ms contre 4,5 ms au banc) : cause inconnue. La PR 36 découpe chaque pas par phase dans
  `server.health` : lire une partie 0.1.21 pour trancher. Les sbires qui « sautent » ressemblaient à des pauses du GC .NET (PR 36 active
  le GC serveur).

### Problèmes ouverts
- Plantage de tous les clients à 14:26 de jeu dans la partie `599f0195` (Faille, 20/12) : cause inconnue, Rengar écarté. Si ça recommence,
  relever la variable `AMBERLINE_SPECTATOR_KEY` du processus de la partie **pendant** la partie, sinon le flux spectateur est indéchiffrable.
- Menu des robots : cliquer sur un nouveau champion ferme le menu sans rien changer. Le serveur accepte la demande, donc le blocage est
  côté client AIR (PR 64 ajoute des journaux).
- Rengar : le saut du passif doit compter comme une attaque de base (PR 63) ; un camp se réinitialise quand le joueur se cache dans un buisson.
- FPS bas (80-100) : pas de cause établie.
- Équipes classées et rotation en classé (écarts AIR 11-12) : laissés tels quels, à reprendre plus tard.
- Restes par champion : un fichier de point de reprise par lettre existe dans les notes du projet (voir le point 7). Les écarts moteur
  signalés y sont listés (cases de buff en production, FaceDirection avant un sort au sol, 0x7A imbriqué dans 0xB7, etc.).
- Échecs de tests connus ou préexistants sur `port/150` : quelques `dominion.greater-relic-channel-*`, `nidalee-trap-trigger-*`,
  des `pets-*`, `protocol.classic-hero-stats-owner-privacy` (données absentes du conteneur), `protocol.production-never-sends-lock-camera`.
  Compare toujours à `port/150` avant de croire qu'un échec vient de ton changement.

## 4. Compiler et tester sous Linux

Le jeu ne peut être lancé que sur Windows par le propriétaire. Ici on compile, on lance des parties sans client (headless) et on compare les paquets.

### Outils
- `dotnet-sdk-10.0` (apt, 10.0.116). Le `global.json` de la racine demande 10.0.302 : le changer en local et le protéger avec
  `git update-index --assume-unchanged global.json`, sans jamais le committer.
- Python 3 avec `capstone`, `pefile`, `pycryptodome`.
- Pour construire un installateur : PowerShell 7.5 (`pwsh`) et Zig 0.14 (`pip install ziglang==0.14.0`).

### Données du jeu (hors dépôt)
- Exe 132 et 150 : `/mnt/project-files/150/data/exe/` (le 150 fait 9 725 800 octets).
- Fichiers du jeu 150 : `/mnt/project-files/150/data/game150-files.tar.gz`. Scripts serveur : `server-scripts-1.0.0.132.zip` (donne
  `projects/lol_game_client/releases/0.0.0.68`). Polices : `fontconfig_en_US-0.0.0.112.txt`, à copier en
  `releases/0.0.0.112/DATA/Menu/fontconfig_en_US.txt`.
- Décompresser le tout dans un dossier, par exemple `/tmp/lol150/files`, et poser `GAME_DATA_ROOT=/tmp/lol150/files`.
  Sans `GAME_DATA_ROOT`, `wirecheck` saute le contrôle des noms hachés : toujours le poser.
- Autre source : le zip client complet `https://files.amberclassic.dev/patch-1.0.0.150-client-bundle.zip` (2,6 Go, vérifier le SHA-256).

### Compiler
```
dotnet build 150/Amberline.slnx -c Release --artifacts-path /tmp/build150 -p:EnableWindowsTargeting=true
```
Les projets de test visent `net10.0-windows` : pour les lancer sous Linux, retirer `Microsoft.WindowsDesktop.App` du
`runtimeconfig.json` des tests construits.

### Tests
`Amberline.Tests` est un exécutable, pas un projet `dotnet test`. Il accepte une sélection par préfixe de nom, par exemple
`protocol.*` (voir `host/tests/Amberline.Tests/Program.cs` pour les options). Ordres de grandeur à la 0.1.20 : `protocol.*` 121/123,
`brain.*` 108/108. Chaque test ciblé doit tourner avec `GAME_DATA_ROOT` posé.

### Partie sans client et `wirecheck`
```
Amberline.Tools match --seed 1 --minutes 15 --speed max --map-id <1|3|8|10> --wire150 sortie.wire
python3 150/tools/protocol/wirecheck.py sortie.wire
```
- `--wire150` écrit chaque paquet tel que le client 150 le reçoit. `wirecheck.py` le compare à ce que lit l'exe 150 (table `READERS` avec
  les adresses des lecteurs). Un paquet trop court ou un opcode sans lecteur relu = échec. Le résultat attendu est **0 défaut**.
- Cartes : 1 = Faille, 3 = ARAM, 8 = Dominion, 10 = Forêt Torsadée.
- `--inject150 fichier` fait envoyer par les sièges des paquets client au format 150 (ex. `150/tools/protocol/humans150.inj`) ;
  avec `--reconnect-seat 5 --reconnect-at 200 --minutes 22` on teste aussi la reconnexion.
- `150/tools/protocol/PROTOCOL-150.md` et `README.md` décrivent les paquets, l'alignement 132 → 150 et l'analyse de l'exe.
  Piège : le « switch monde » donne un faux cas pour un opcode enregistré par objet ; vérifier dans la liste des enregistrements.
- Un fichier `.pyc` (`150/tools/protocol/__pycache__/wirecheck.cpython-313.pyc`) est suivi par git sur certaines branches ; ne pas
  supprimer le dossier, le script de build refuse un arbre sale.

### Construire une version
`host/tools/build-server.ps1 -Patch 150 -Layout Home -Version x.y.z`, ou le script de la branche d'intégration
`/mnt/project-files/150/integration/build-0120.sh <dépôt> <version> <sortie>`. Sortie : `Amberline-150-<v>-win-x64.zip`,
`Amberline-150-Player-<v>.exe` et une AppImage Linux du joueur (`150/tools/build-linux-appimage.sh`). Une version se fait ainsi :
mise à jour de l'intégration, compilation, `wirecheck` sur les cartes, `protocol.*`, construction, puis copie dans les fichiers projet.
Le propriétaire déclare « version » seulement après ces vérifications.

## 5. Les replays Riot (la vérité de référence)

Ce sont de vraies parties du serveur Riot enregistrées par LoLReplay. On y lit exactement ce que Riot envoie, ce qui permet de
comparer nos scripts, un sort à la fois.

- Source : l'item archive.org `lrpkts_420.7z`. Contenu utile : 3 replays en 1.0.0.150 + 3 ajoutés le 20/12 (soit 6), 1 en 1.0.0.1501 (Chine),
  73 en 1.0.0.151 (même protocole), 42 en 1.0.0.152, 4 en 154. Ensemble 150 + 151 : 102 champions sur 106 (manquent Poppy, Sejuani,
  Udyr, Viktor ; le 152 ajoute les trois premiers, mais il date de la présaison 3 : à recouper).
- Les replays d'un joueur ne montrent que ce que ce joueur voyait (brouillard de guerre) ; un replay spectateur montre tout.
- Outils, dans `150/tools/replay/` :
  - `lrf150.py replay.lrf sortie.jsonl.gz` : décode un `.lrf` (QuickLZ, ENet + Blowfish pour un replay joueur, morceaux pour un spectateur).
    L'id réseau en delta (marqueur `0x20`) est un **entier signé** ; une ancienne version le lisait non signé et se trompait d'unité.
  - `towire.py` : convertit le décodé au format « wire » (comme `match --wire150`). `unbatch.py` ouvre les lots 0xFF.
  - `spellcompare.py` : compare, sort par sort, ce que Riot envoie (effets, buffs, missiles, animations, délais) à une trace de notre serveur :
    `GAME_DATA_ROOT=... python3 spellcompare.py --riot 150_*.wire --riot151 1.0.0.151_*.wire --ours trace150.wire --champion Elise --out elise.md`.
    Les fichiers 151 passent par `--riot151` : ce qui n'y est vu qu'en 151 est marqué « vu seulement en 151 ».
  - `wirecheck.py <wire Riot>` contrôle nos règles de tailles contre Riot lui-même.
- Faits établis utiles : le `clientHash` des replays 150 est le MD5 de notre exe 150. Le protocole 151 est le même que le 150
  (91 de 92 tailles fixes identiques). Le 154 change `0x9B`/`0x5B` et `0x87`.
- Règle déjà vérifiée : un buff de type « Internal » n'est jamais envoyé. Riot envoie lui-même les variantes d'effets selon la
  peau (garder `BBGetSkinID`). Instacast : voir `150/scripts/README.md` et les notes par lettre.

## 6. Le VPS

Windows, une seule machine qui héberge le 132 et le 150 côte à côte. Rien du 150 ne doit toucher au 132. Le 132 reste dans ses dossiers,
ses ports et ses règles ; chacun n'arrête que ses propres processus. Le VPS n'a ni git ni `gh`. Il n'est joignable ici que par une
session de contrôle à distance (Remote Control) sur le dossier `C:\amber-lab`.

### Chemins
- 150 installé : `C:\Amberline 150` (`app\platform` = la plateforme, `app\server` = le serveur de partie, `data\` = réglages et journaux).
  Journaux : `C:\Amberline 150\data\logs`. Réglages : `data\platform.json` (`selfRegistration` doit être `true`).
- Clients de référence : `C:\amber-lab\clients\1.0.0.150` (`jeu\`, `air\`, `hotfix-serveur\`).
- Zip du bundle client servi au public : `C:\amber-files\` (Caddy), adresse
  `https://files.amberclassic.dev/patch-1.0.0.150-client-bundle.zip`.
- Caddy : `C:\Caddy\Caddyfile` (bloc `play150.amberclassic.dev` vers le port 8591). Recharger Caddy sans l'arrêter.
- Bot Discord : `C:\AmberBot\bot.py`.
- Sauvegardes : `C:\amber-lab\150-sauvegarde-hotfix-serveur\` et les fichiers `.bak-0120*` à côté des fichiers modifiés.

### Ports du 150
| Usage | Port |
|---|---|
| Plateforme (local) | 8590 |
| Amis, HTTPS (Internet) | 8591 |
| RTMP (local) | 2299 |
| Chat serveur (local) | 5232, relais hôte 127.0.0.150:5222 |
| Parties UDP (Internet) | 5419 à 5422 |
| Spectateurs (local) | 8188 |
Le 132 utilise 8490, 8491, 2199, 5222, 5319-5322 et 8088. Ne pas ouvrir à Internet : 8590, 2299, 5232, 8188.

### Démarrer, redémarrer
- Lancer le 150 uniquement par `C:\Amberline 150\Lancer Amberline 150 (VPS).cmd` (raccourci bureau « Amberline 150 (VPS) »). Ce `.cmd`
  pose `AMBERLINE_SPECTATOR_GRID_PORT=8188` pour le seul processus du 150. **Ne pas utiliser `setx`** : le 132 lit la même variable
  et partirait lui aussi sur 8188.
- Le propriétaire éteint et relance lui-même les serveurs. Ne rien redémarrer sans son accord.
- Chaque partie tourne dans son propre `Amberline.Server.exe` (lancé depuis `app\server`). La plateforme (`app\platform`) a ses
  propres copies des DLL : pour un hotfix, **poser les fichiers dans les deux dossiers**. Remplacer une DLL ne suffit pas : il faut
  relancer Amberline 150 pour qu'elle serve. Un changement qui touche seulement les parties s'applique dès la partie suivante.
  Un fichier verrouillé se renomme d'abord en `.old-hf`.
- Installer le 150 depuis le **bundle** (qui contient `releases\0.0.0.68` et la langue `0.0.0.112`), pas depuis le seul dossier `jeu\`.
- Étapes complètes d'une installation : `/mnt/project-files/150/integration/etapes-vps-0120.md`.

### Retour arrière
Lancer `C:\amber-lab\150-sauvegarde-hotfix-serveur\REVENIR.ps1`, puis relancer Amberline 150 par le `.cmd`. Pour une version entière,
réinstaller la précédente par son `START-HERE.cmd` : les réglages restent.

## 7. Ce qui n'est PAS dans le dépôt

Les fichiers du projet sont dans un dossier partagé hors dépôt, `/mnt/project-files/150/` (monté en réseau ; ne pas parcourir toute la
racine, mettre une barre oblique finale). Si tu n'y as pas accès, demande-les au propriétaire. Contenu :

- `data/` : exe 132 et 150, fichiers du jeu 150 (160 Mo), scripts serveur, polices, code serveur RiotZed public, scripts et inibin du 132.
- `replays/` : les replays `.lrf` du 150 et leurs paquets décodés, `LISEZMOI.md` (source, format, méthode), `OUTILS.md`, `151/` et
  `152/` (décodés, avec `CHAMPIONS.md` par champion), `wire/` (archives de paquets au format wire), dossiers d'outils par lettre.
- `release-0.1.x/` : chaque version construite (zip serveur, exe joueur, AppImage, empreintes), jusqu'à la 0.1.20. `client/`,
  `client-0.1.6/`, `client-11-langues/` : le bundle client en morceaux de 480 Mo (`recoller-client-150.cmd` les recolle) ;
  `langue/` : un zip par langue.
- `hotfix-serveur/` : les zips du hotfix (build 1 et 2) et leurs listes de fichiers ; `hotfix-elise-*` : anciens essais.
- `integration/` : `integre.sh` (fusionne toutes les PR ouvertes), patchs de résolution de conflits, `build-0120.sh`,
  `etapes-vps-0120.md`.
- `notes/` : notes de travail par thème et par lettre de champion (`lettre-*`, `passe-*`, `moteur-paquets`, `moteur-sorts`,
  `objets`, `vfx`, `wiki-2012`, `anciens-champions-133-150.md`), avec les petits scripts d'analyse utilisés. Les points de reprise par
  champion sont là : les lire avant de toucher un champion.
- `depot-150/` : export vers le dépôt public `amberclassic-150` (`export.sh`, notes de version). `logs/` : journaux de parties de test.
  `INSTALL-150.md`, `test-en-jeu-protocole-150.md`, `wip/` (patchs en cours non intégrés), `site/`, `journal/`, `son/`.

Un second dépôt existe : `amberclassicdev/amberclassic-150` (public). C'est un export de `port/150` (un seul commit par export,
sans l'historique), avec les releases `p150-v<version>`. La source de vérité reste `amberclassic`/`port/150`.

## 8. Façon de travailler qui a marché

1. Lire le point de reprise du champion ou du thème dans `notes/`.
2. Lancer une partie headless avec les champions concernés, tracer ce que notre serveur envoie, la comparer à Riot avec `spellcompare.py`.
3. Corriger le script (`150/scripts/Spells/*.lua`, `150/scripts/Characters/*.lua`) ou le moteur dans `150/src/`, jamais `host/`.
4. Test ciblé + `wirecheck` sur une partie concernée. Une PR par sujet vers `port/150`, sans la fusionner.
5. Laisser un point de reprise (ce qui est fait, mesuré, laissé, avec les outils) pour la personne suivante.
