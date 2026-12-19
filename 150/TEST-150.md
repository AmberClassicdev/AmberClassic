# Tester Amberline 150 (0.1.5)

Release 0.1.5, construite depuis `port/150` au commit 808811b (la 0.1.2, plus le lancement de partie depuis le salon, les maîtrises sans textes anglais, la correction de l'erreur 500 après l'identifiant et d'autres champions : Shen, Akali, Lee Sin, Master Yi, Miss Fortune, Nocturne, Xin Zhao, Warwick). Fais les étapes dans l'ordre. À chaque point, note OK ou ce que tu
vois. Les journaux sont dans `<dossier d'installation>\data\logs` : joins-les à tout problème.

## 0. Avant d'installer (deux réglages, sans eux la partie est incomplète)

1. **Scripts serveur (anciens champions, objets, maîtrises).** Le client 150 n'a plus le code des sorts : c'était la part du serveur.
   Il vient maintenant avec l'installation du 150 elle-même (`server-scripts-1.0.0.132.zip`, tiré de la release officielle du jeu
   0.0.0.68), plus besoin d'Amberline 132 ni de `GAME_SCRIPTS_ROOT`. Tant que l'installateur ne le pose pas seul, décompresse ce zip
   dans le dossier `game` de l'installation, comme le zip de langue. Il crée `projects\lol_game_client\releases\0.0.0.68`. Au
   démarrage, le journal `C:\Amberline 150\data\logs\amberline-<date>.log` écrit `Server scripts: <dossier>` (ou `NOT FOUND`).

2. **Textes anglais du 150** (`langue-en_US-150.zip`). Sans ce fichier, les maîtrises s'appellent « Mastery 211 », etc., sans
   description (elles marchent quand même). Après l'installation (étape 1), décompresse ce zip dans le dossier `game` de l'installation, par exemple
   `C:\Amberline 150\game`. Il crée `projects\lol_game_client_en_us\releases\0.0.0.112\DATA\Menu\fontconfig_en_US.txt`.

## 1. Installation (sur ton PC d'abord, le VPS ensuite)

Si une version précédente est déjà installée : lance le `START-HERE.cmd` de la 0.1.5 et réponds `Y` à **Update this Amberline now?**. Tes
réglages restent, y compris le zip de langue dans `game`. Passe ensuite à l'étape 2.

- [ ] Dézippe `Amberline-150-0.1.5-win-x64.zip`, lance `START-HERE.cmd`. La fenêtre s'appelle **Amberline 150 setup**.
- [ ] Étape 1 : `1`. Étape 2 : le dossier `jeu` puis le dossier `air` de `C:\amber-lab\clients\1.0.0.150`. Étape 3 : Entrée
      (`C:\Amberline 150`). **Delete the originals?** : `N`.
- [ ] Une icône **Amberline 150** apparaît. La page `http://127.0.0.1:8590` s'ouvre. Le 132 marche toujours sur `8490`.
- [ ] Page de configuration : nom, dossiers, ton identifiant, adresse.
- [ ] Le réglage 2 de l'étape 0 (zip de langue dans `game`), puis redémarre Amberline 150.
- [ ] Dans le journal (`data\logs`), la ligne `Host chat relay: 127.0.0.150:5222 -> 127.0.0.1:5232` apparaît.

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
- Rien de tout ça n'a été lancé sur Windows avant toi : la construction s'est faite sous Linux.
