# Tester Amberline 150 (0.1.6)

Release 0.1.6, construite depuis `port/150` (la 0.1.5, plus : seul le 150 est nécessaire, sans jeu 132 ni Amberline 132 ; la sélection
des champions du 1.70 ; l'accueil de la boutique d'octobre 2012 ; la liste des champions qui suit le dossier AIR ; d'autres anciens
champions aux valeurs 1.0.0.133-150). Fais les étapes dans l'ordre. À chaque point, note OK ou ce que tu vois. Les journaux sont dans
`<dossier d'installation>\data\logs` : joins-les à tout problème.

## 0. Ce qu'il faut

Seul le 150. Plus besoin d'Amberline 132, du jeu 132 ni de `GAME_SCRIPTS_ROOT` (tu peux supprimer cette variable : `setx` ne
l'efface pas, passe par « Modifier les variables d'environnement pour votre compte » de Windows).

Le client 150 n'a plus le code des sorts : c'était la part du serveur. Ce code (les scripts serveur, tirés de la release officielle du
jeu 0.0.0.68) et les textes et voix anglais (projet de langue 0.0.0.112) viennent maintenant avec le **client bundle**
`patch-1.0.0.150-client-bundle.zip` de la 0.1.6, et l'installateur les pose seul à côté du jeu.

## 1. Installation

### Déjà installé (ta 0.1.5) : pas de nouveau jeu à télécharger

1. Décompresse `server-scripts-1.0.0.132.zip` (5 Mo) dans le dossier `game` de l'installation, `C:\Amberline 150\game`. Il crée
   `projects\lol_game_client\releases\0.0.0.68`.
2. Décompresse `langue-en_US-150.zip` (350 Mo, celui du dossier `150/langue`) au même endroit, même si un zip du même nom a déjà
   été posé : le premier (310 Ko, versions 0.1.1 à 0.1.5) n'avait que les textes. Il crée
   `projects\lol_game_client_en_us\releases\0.0.0.112` avec `DATA\Sounds`. Sans lui le jeu n'a aucune voix (annonceur, champions) ;
   `r3dlog` écrit alors « Failed to load desired language locale: LoL_Audio_en_US.fev ».
3. Lance le `START-HERE.cmd` de la 0.1.6 et réponds `Y` à **Update this Amberline now?**. Tes réglages restent.

- [ ] Au démarrage, le journal `C:\Amberline 150\data\logs\amberline-<date>.log` écrit `Server scripts: <dossier>` (pas `NOT FOUND`).

### Nouvelle installation (un autre PC, le VPS, un joueur qui héberge)

- [ ] Dézippe `Amberline-150-0.1.6-win-x64.zip`, lance `START-HERE.cmd`. La fenêtre s'appelle **Amberline 150 setup**.
- [ ] Étape 1 : `1`. Étape 2 : à la question du jeu, colle le chemin du client bundle `patch-1.0.0.150-client-bundle.zip` de la 0.1.6
      (ou glisse le fichier dans la fenêtre) ; la question de l'AIR est alors sautée. Étape 3 : Entrée (`C:\Amberline 150`).
- [ ] Le jeu, le client AIR, les scripts serveur et la langue anglaise arrivent dans `C:\Amberline 150`, sans autre étape. Le journal
      écrit `Server scripts: C:\Amberline 150\game\projects\lol_game_client\releases\0.0.0.68`.
- [ ] Une icône **Amberline 150** apparaît. La page `http://127.0.0.1:8590` s'ouvre.
- [ ] Page de configuration : nom, ton identifiant, adresse.
- [ ] Dans le journal, la ligne `Host chat relay: 127.0.0.150:5222 -> 127.0.0.1:5232` apparaît.

Si tu choisis les dossiers `jeu` et `air` à la main au lieu du bundle, les scripts serveur et la langue ne sont repris que s'ils sont
posés à côté du dossier du jeu (`<parent>\projects\lol_game_client\releases\0.0.0.68` et `<parent>\projects\lol_game_client_en_us`).

## 2. Connexion

- [ ] **Play** sur le tableau de bord : le client AIR 1.70 s'ouvre. Connexion avec ton identifiant.
- [ ] Le chat se connecte, sans « could not connect to PVP.NET chat ». La liste d'amis s'affiche.
- [ ] Les deux en même temps : le 132 ouvert et connecté pendant que le 150 l'est.

## 3. Salon

- [ ] Profil, boutique, runes : les pages s'ouvrent.
- [ ] Maîtrises : modifier une page, l'enregistrer, la changer de page par défaut, se reconnecter : la page est gardée.
- [ ] Partie personnalisée : créer, ajouter des bots, sélection des champions. Les 15 nouveaux champions sont dans la liste
      (Darius, Diana, Draven, Elise, Fiora, Hecarim, Jayce, Kha'Zix, Lulu, Nautilus, Rengar, Syndra, Varus, Ziggs, Zyra).
- [ ] Salon de chat de la partie personnalisée : on y écrit et on se lit.

## 4. Accepter la partie (file)

Il faut une file qui trouve une partie (un ami, ou deux comptes).

- [ ] Partie trouvée : la fenêtre d'acceptation s'ouvre, décompte de 10 s.
- [ ] Tout le monde accepte : la sélection des champions s'ouvre.
- [ ] Une autre fois, un joueur refuse : « This match has been declined. ». Ceux qui avaient accepté reviennent dans la file.
- [ ] Une autre fois, personne ne répond : au bout de 10 s, boutons grisés, « Leaving game... ».

## 5. Partie (Faille de l'invocateur, bots)

- [ ] Chargement jusqu'au bout, la partie démarre. Sbires, tourelles, boutique.
- [ ] Buffs bleu et rouge : prendre le camp, le buff s'affiche avec sa durée. Annonce quand un camp est vidé.
- [ ] Mourir : le récapitulatif de mort s'affiche. Les chiffres flottants (dégâts, or, expérience) s'affichent.
- [ ] Projectiles : Ezreal Q, Ahri Q, Draven R. Pour chacun : point de départ, vitesse, portée.
- [ ] Un projectile lancé hors de vision qui entre dans ta vision : il apparaît en vol, au bon endroit.
- [ ] Fin de partie : écran de fin, retour au salon.

## 6. Champions à regarder

- [ ] Varus Q : la flèche part quand tu **relâches** la touche.
- [ ] Jayce : tirs chargés (Q au canon à travers la porte d'accélération, E).
- [ ] Sona : attaques de base (et les auras).
- [ ] Effets visuels : Kha'Zix (marque d'isolement), Ahri, Elise (deux formes), Nidalee (deux formes).
- [ ] Fiora : Riposte sur les gros sbires.
- [ ] Garen (passif, Q), Twitch W (fiole de venin), Jax E (Contre-attaque : 2 s, relance après 1 s).
- [ ] Janna, Kassadin, Kayle : sorts et valeurs comme dans les infobulles 150.
- [ ] Les autres nouveaux : chaque sort part, touche et fait des dégâts. Les valeurs suivent les infobulles 150.

## 7. Tutoriel

- [ ] Tutoriel de base : il se lance, les sbires d'ouverture arrivent, les étapes s'enchaînent jusqu'à la fin.

## Connu, pas à signaler

- Les 15 nouveaux champions peuvent être invisibles en partie : correction en cours.

- Déplacement des unités par le serveur en C# (l'aide `exehost` n'est pas encore portée au 150) : de petits écarts de trajectoire
  sont possibles.
- Lanceur 2011 coupé sur le 150 : **Play** ouvre toujours le client AIR directement.
- Rien de tout ça n'a été lancé sur Windows avant toi : la construction s'est faite sous Linux. La pose des scripts serveur par
  l'installateur a un test Windows (`server.p150-client-zip-brings-the-server-scripts`) qui n'a pas pu tourner ici.
