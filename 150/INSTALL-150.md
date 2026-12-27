# Amberline 150 : installateur, VPS et joueurs

Guide pas à pas pour la ligne 1.0.0.150 (client AIR 1.70). Le 132 (Amberline 132) n'est pas touché : les deux s'installent et
tournent sur la même machine.

## Ce qui sépare le 150 du 132

| | Amberline 132 | Amberline 150 |
|---|---|---|
| Nom du programme, icône du bureau | Amberline 132 | Amberline 150 |
| Dossier d'installation proposé | `C:\Amberline 132` | `C:\Amberline 150` (ou `C:\amber-lab\150`, voir plus bas) |
| Zip de l'installateur | `Amberline-132-<version>-win-x64.zip` | `Amberline-150-<version>-win-x64.zip` |
| Application des joueurs | `Amberline-132-Player-<version>.exe` | `Amberline-150-Player-<version>.exe` |
| Étiquette des versions | `p132-v<version>` | `p150-v<version>` |
| Lien d'invitation (`line`, lien `...-player:`) | 132, `amberline-132-player` | 150, `amberline-150-player` |
| Règles du pare-feu Windows | Amberline 132 sign-in / games | Amberline 150 sign-in / games |
| Page locale (web) | 8490 | 8590 |
| Port des amis (HTTPS, ouvert sur Internet) | 8491 | 8591 |
| RTMP (local) | 2199 | 2299 |
| Chat de la plateforme (local) | 127.0.0.1:5222 | 127.0.0.1:5232 |
| Chat du client AIR sur le PC hôte | 127.0.0.1:5222 | 127.0.0.150:5222 (relais vers 5232) |
| Parties (UDP, ouvert sur Internet) | 5319 à 5322 | 5419 à 5422 |
| Dossier RADS | `C:\rads132` | `C:\rads150` |

### Le chat sur le PC hôte (« Jouer sur ce PC »)

Le client AIR 1.70 ouvre toujours son chat sur le port 5222, à l'adresse écrite dans `xmpp_server_url` (vérifié dans le client :
`ChatServiceImpl.connect` remplace le port 0 par 5222). Le 132 tient `127.0.0.1:5222`. Le 150 écoute donc sur une autre adresse
locale, `127.0.0.150:5222`, et recopie chaque connexion vers son propre chat `127.0.0.1:5232`. La copie du client AIR de l'hôte
reçoit `xmpp_server_url=127.0.0.150`. Windows envoie toute la plage `127.x.x.x` vers la machine elle-même : rien à configurer, et le
132 garde son port.

Chez un ami, rien ne change : son application écoute `127.0.0.1:5222` sur son PC et relaie vers l'hôte. Un ami ne peut donc pas
lancer le 132 et le 150 en même temps sur son PC.

### Ce qui n'est pas encore prêt

- Le déplacement des unités utilise la version C# du serveur. L'aide `exehost` (qui exécute le code de déplacement du jeu) a encore
  les adresses du 132 : elle reconnaît l'exe 150 mais refuse de s'en servir tant que ses adresses ne sont pas portées. Le jeu
  marche sans elle, avec de petits écarts de trajectoire possibles.
- Le lancement « classique » (lanceur 2011) est coupé sur le 150 : il partage le dossier RADS du registre avec le 132 et
  supprimerait sa disposition. Le 150 démarre toujours de la façon habituelle.
- Rien n'a été lancé en vrai ici : la compilation et les tests ont tourné sous Linux. L'installation et la partie sont à vérifier
  sur Windows.

## 1. Fabriquer l'installateur (sur ton PC)

Il faut les mêmes outils que pour le 132 : PowerShell 7, le SDK .NET 10 et Zig. Le dépôt doit être à jour sur la branche
`port/150`, sans modification locale.

```powershell
cd <dossier du dépôt>
git checkout port/150
git pull
pwsh -NoProfile -File .\host\tools\build-server.ps1 -Patch 150 -Layout Home -Version 0.1.0 `
  -GameRoot "C:\amber-lab\clients\1.0.0.150\jeu" -AirRoot "C:\amber-lab\clients\1.0.0.150\air"
```

À la fin, le dossier de sortie (affiché par le script, sous `.artifacts`) contient :

- `Amberline-150-0.1.0-win-x64.zip` et son `.sha256` : l'installateur, comme celui du 132 ;
- `Amberline-150-Player-0.1.0.exe` et son `.sha256` : l'application des joueurs ;
- les notes de version et la commande `gh` pour publier (le script ne publie rien lui-même).

Le script vérifie que `League of Legends.exe` est bien celui du 150 (SHA-256 `0F830C64...3BA1F0`, 9 725 800 octets) et
qu'aucun fichier du jeu ou du client AIR n'entre dans le zip.

Autre façon, sans zip : double-cliquer `150\START-HERE.cmd` dans le dépôt. Il compile et installe directement sur le PC où il
tourne.

## 2. Installer sur le VPS, à côté du 132

1. Copie `Amberline-150-0.1.0-win-x64.zip` sur le VPS (Bureau à distance, copier-coller).
2. Copie aussi le client bundle du 150, `patch-1.0.0.150-client-bundle.zip` (à partir de la 0.1.6 : le jeu, le client AIR, les
   scripts serveur et la langue anglaise), sur le VPS, sur le disque C: (noms courts des fichiers). Ne le décompresse pas.
3. Décompresse tout le zip dans un nouveau dossier, par exemple `C:\amber-lab\150-setup`.
4. Double-clique `START-HERE.cmd`. La fenêtre s'appelle **Amberline 150 setup**.
   - Étape 1 : tape `1` (**On this PC**).
   - Étape 2 : à la question du jeu, colle le chemin du client bundle (ou glisse le fichier dans la fenêtre). La question de l'AIR est
     alors sautée. Avec les dossiers `jeu` et `air` choisis à la main, les scripts serveur et la langue ne viennent que s'ils sont
     posés à côté du dossier du jeu (`projects\lol_game_client\releases\0.0.0.68`, `projects\lol_game_client_en_us`) : sans les
     scripts, le journal écrit `Server scripts: NOT FOUND` et les anciens champions, les objets et les maîtrises n'ont pas de code.
   - Étape 3 : le dossier d'installation. Appuie sur Entrée pour `C:\Amberline 150`, ou tape `C:\amber-lab\150`. Ce dossier doit
     être nouveau ou vide : l'assistant refuse un dossier qui contient déjà d'autres fichiers, et celui du 132.
   - **Delete the originals?** (dossiers choisis à la main seulement) : réponds `N` pour garder tes dossiers d'origine.
5. La fenêtre **Amberline** copie le programme, le jeu, le client AIR, les scripts serveur et la langue, met une icône **Amberline 150** sur le bureau et ouvre
   `http://127.0.0.1:8590` dans le navigateur du VPS.
6. Page de configuration :
   - nom du serveur (celui que verront les joueurs) ;
   - les dossiers du jeu (déjà remplis) ;
   - ton identifiant ;
   - l'adresse : l'adresse publique du VPS (la même que pour le 132).
7. Pare-feu :
   - Windows : sur le tableau de bord, **Allow through Windows Firewall** crée **Amberline 150 sign-in** (TCP 8591) et
     **Amberline 150 games** (UDP 5419-5422). Les règles du 132 restent.
   - Pare-feu de l'hébergeur (panneau du VPS) : ouvre TCP 8591 et UDP 5419 à 5422, comme tu l'as fait pour 8491 et 5319-5322.
   - Laisse fermés sur Internet : TCP 8590, 2299, 5232 (ils ne servent qu'en local).
8. Le 132 et le 150 peuvent tourner en même temps : aucun port en commun. Le 150 ne lit rien du 132 : seul le 150 est installé.

Pour mettre à jour plus tard : nouveau zip, même `START-HERE.cmd`, il propose **Update this Amberline now?**.

## 3. Donner le 150 aux joueurs

Chaque joueur a besoin de quatre choses :

1. **Le lien d'invitation** : sur le tableau de bord du 150, ou sur **Add a user**. C'est un lien de la ligne 150 : le
   joueur ne peut pas l'utiliser dans Amberline 132 Player.
2. **L'application Amberline 150 Player** (`Amberline-150-Player-0.1.0.exe`). Deux façons :
   - Publication : une version GitHub étiquetée `p150-v<version>` sur le dépôt du 150, `AmberClassicdev/amberclassic-150` (celui
     que lisent la mise à jour et la page Join), avec le zip, l'exe, l'AppImage et leurs `.sha256`. La page Join du 150 est
     `https://amberclassicdev.github.io/amberclassic-150/join/` : GitHub Pages de ce dépôt (branche `main`, dossier `/docs`), copie
     de `150/docs/join/index.html`. Tant que les Pages ne sont pas activées, le lien d'invitation n'ouvre aucune page.
   - Sans publication : envoie l'exe toi-même. Le joueur le lance et colle le lien d'invitation dans la case
     **Paste the invite link the host sent you.**
3. **Le jeu et le client AIR 150**. Le plus simple : dans **Settings**, **Game files**, coche **Share the game files with
   players** puis **Save**. L'installation du joueur propose alors de télécharger le jeu depuis ton serveur, en un clic, fichier par
   fichier : rien à décompresser. Le téléchargement contient le jeu, le client AIR et la langue anglaise (voix comprises). Sinon, le
   joueur choisit sa propre copie du 150.
   - Si **Settings** affiche « Your game has no voice files », ton installation n'a que le petit zip de langue des versions 0.1.1 à
     0.1.5 : les joueurs n'auraient ni annonceur ni voix. Pose le dossier `projects\lol_game_client_en_us` du client bundle 0.1.6
     dans `game\projects` de ton installation, puis **Save**.
   - Téléchargement en un seul zip (comme le 132) : si `https://files.amberclassic.dev/patch-1.0.0.150-client-bundle.zip` répond avec
     le client bundle 0.1.6 exact (2 610 703 841 octets, SHA-256 `7a25847d79f761c05bb40db27ee05fb984b19f39dc84c36b6dc47a1f26c329aa`),
     une nouvelle installation prend ce zip d'abord, le vérifie, l'installe et le supprime. Sinon (fichier absent ou différent), elle
     prend le téléchargement fichier par fichier de ton serveur. La case **Share the game files with players** doit rester cochée
     dans les deux cas.
     Le zip du client, ceux des langues et celui des cartes Autumn/Winter arrivent par 4 connexions à la fois, ou une seule si le
     serveur du fichier n'accepte pas les plages (`Range`).
4. **Les composants Windows du jeu**. Le jeu de 2012 a besoin de DirectX (juin 2010, `d3dx9_39.dll`) et de Visual C++ 2005
   (x86), absents d'un Windows récent qui n'a jamais eu de jeu de cette époque. À la fin de l'installation, et à chaque lancement s'il
   en manque encore un, l'application du joueur télécharge chez Microsoft (download.microsoft.com, fichiers vérifiés) ce qui manque et
   l'installe. Windows demande alors l'autorisation, éditeur « Microsoft » : le joueur répond **Oui**. Si c'est refusé, le jeu risque
   de ne pas démarrer, et la question revient au lancement suivant.
5. **Pas de DXVK.** Les versions 0.1.22 à 0.1.25 posaient le `d3d9.dll` de DXVK à côté du jeu ; c'est retiré. À chaque lancement,
   l'application supprime ce fichier (seulement s'il est exactement celui de DXVK 2.7.1) et `amberline-dxvk.txt`. Un `d3d9.dll` du
   joueur n'est jamais touché.
6. **Limite d'images.** Au lancement, l'application corrige deux octets de la limite d'images du jeu, en mémoire seulement
   (`GameFrameLimiter.cs`). `League of Legends.exe` n'est pas modifié sur le disque, et le réglage « Images/sec max » reste celui du
   joueur. Le journal du lancement dit « frame limiter: corrected in memory » ; si la correction ne se pose pas, le jeu démarre quand même.

L'application du joueur s'installe dans son propre dossier (`Amberline 150 Player`), avec sa propre icône : un joueur qui a déjà
Amberline 132 Player garde les deux.

### Joueurs sous Linux : l'AppImage

Comme pour le 132, un joueur Linux (ou Steam Deck) reçoit `Amberline-150-Player-<version>-x86_64.AppImage` : un double-clic
installe tout dans une fenêtre avec une barre de progression (GE-Proton, le runtime Steam, DirectX), puis ouvre la même
application joueur que sous Windows. Guide du joueur : [LINUX.md](LINUX.md). Elle se fabrique sous Linux (pas sous Windows),
à partir de l'exe joueur de la même version :

```sh
sh 150/tools/build-linux-appimage.sh 0.1.20 Amberline-150-Player-0.1.20.exe <dossier de sortie>
```

Elle contient l'exe joueur et umu-launcher ; on la publie à côté de l'exe (même version GitHub ou lien direct). Son script
est la copie 150 `150/src/Amberline.AirCompanion/player/linux.sh` ; le `-linux.sh` que sort `build-server.ps1` vient encore
de la copie partagée de `host/` (sans barre de progression), il marche aussi mais l'AppImage est la voie conseillée.

## 4. Vérifier que tout marche

Sur le VPS :

- `http://127.0.0.1:8590` s'ouvre, et `http://127.0.0.1:8490` (le 132) aussi ;
- dans la fenêtre Amberline 150, la ligne `Host chat relay: 127.0.0.150:5222 -> 127.0.0.1:5232` apparaît au démarrage ;
- **Play** sur le tableau de bord du 150 : connexion, puis la liste d'amis et le chat fonctionnent (c'est ce que le relais règle).

Chez un joueur : lien d'invitation, connexion, salon personnalisé, sélection des champions, partie.

Si quelque chose bloque, note le code d'erreur (par exemple `A-NET-01`) et le message de la fenêtre Amberline 150.
