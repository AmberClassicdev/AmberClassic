# Tower defense : interfaces communes

Projet personnel, hors serveur en ligne. Rien ne tourne sans `AMBERLINE_TD=1`.

## Qui possède quoi

| Dossier | Fil |
|---|---|
| `Shared/`, `TowerDefenseSetup.cs`, `150/tools/towerdefense/`, raccord dans `ProductionMatchComposition.cs` | carte et assemblage |
| `Rules/` : vagues, ennemis, boss, vies, or gagné, difficultés, coop, 1v1, fin de partie | règles |
| `Towers/` : pose, cible, sorts, améliorations, vente | tours |
| `Hero/` : unité du joueur (`PlayerUnit.cs`) | unité |

On ne modifie que son dossier. Pour changer `Shared/`, demander au fil « carte et assemblage ».
Chacun travaille sur sa propre branche, partie de `claude/project-thread-90aixa` ; le fil « carte et assemblage » fusionne.
L'ajout de votre module à la liste de `TowerDefenseSetup.Create` se fait dans votre branche : c'est la seule ligne permise hors de votre dossier.

## Brancher une part

Une classe `ITowerDefenseModule` par part : `Start(game)` une fois, champions présents ; `Tick(now)` à chaque pas (30 par seconde). Ordre : règles, tours.
La logique pure (chiffres, tables, équilibrage) reste dans des classes sans dépendance au moteur, pour être testée seule.

## `ITowerDefenseGame` (`Shared/Contracts.cs`)

- **Trajet** : `Map.Lanes[i]` : `Path`, `Total`, `At(distance)`, `Hero`, `Nexus`. Deux voies, une par joueur ; la gauche est la 0.
- **Ennemis** : `Enemies`, le plus avancé en premier, avec `Progress` (distance parcourue). `Spawn(TowerDefenseSpawn)` : modèle, voie, PV, vitesse, armures, vies perdues, prime, départ en cours de route. Le jeu les fait marcher et les relance après un étourdissement ou une projection.
- **Pose** : `Map.CanBuild(point, rayon)` et `Map.ZoneAt(point)`. Les autres tours sont à vérifier par `Towers/`, qui tient aussi la liste `Towers`.
- **Or** : c'est l'or du champion, affiché par le client. `Gold`, `TrySpend`, `Give`, et rien d'autre. La prime d'un ennemi n'est pas versée toute seule : c'est aux règles.
- **Vies, vagues, fin** : tenues par les règles, qui appellent `RaiseWaveStarted/Ended` et `RaiseGameEnded`. Tout le monde écoute `WaveStarted`, `WaveEnded`, `GameEnded`.
- **Combat** : `EnemyKilled(ennemi, tueur)`, `EnemyLeaked(ennemi)`, `EnemyDamaged(ennemi, source, montant, Champion|Tower|Other)`.
- **Texte à droite de l'écran** : `ShowLine(clé, titre, détail)`. Clés 0 à 9 règles, 10 à 19 tours. Les textes partent tels quels au client.  Avec `only: joueur`, seul ce joueur voit la ligne ; `Engine.SendTo(champion, paquet)` fait de même pour un paquet.
- **Ligne d'état en haut de l'écran** : `ShowStatus(joueur, new PanelStatus(vague, vies, ce qui suit, secondes, bouton))`, à appeler à chaque pas ; elle ne part que si elle change. Le film décompte seul. Le bouton envoie `!wave`. Réservée aux règles.
  Ligne envoyée au film, 128 octets au plus : `[TDA]bar|vague|vies|suite|secondes|bouton` (secondes à -1 : pas de décompte ; bouton vide : pas de bouton) ; `[TDA]bar` seul retire la ligne.
- **Cartes à choisir** : `Ask(joueur, this, titre, 1 à 3 cartes, choix => …)` et `Withdraw`. Un seul panneau par écran : les questions des différentes parts attendent leur tour. Il faut le film du chat modifié (`150/tools/towerdefense/hud`, copie prête : `/mnt/project-files/tower-defense/champion/HudChat.gfx`, à poser dans `DATA/Menu` de la copie du client).
- **Infobulle à la souris** : `Towers/TowerTips.cs`. Le film du chat cherche lui-même la tour sous la souris et ne demande le texte (`!td tip n`) qu'en arrivant dessus : une ligne envoyée pendant l'appui sur Entrée referme le chat du joueur.
  Lignes envoyées au film : `[TDA]tipcam|x|y|z|dx|dy|dz` (caméra, direction en dix millièmes), `[TDA]tiptower|n|tour à demander|x|y|z|hauteur|demi-largeur`, `[TDA]tipgone|n` ; puis le texte : `[TDA]tip|n|titre|mot à droite`, `[TDA]tiptext|texte` (plusieurs, mis bout à bout ; `^` va à la ligne), `[TDA]tipshow`. Il faut un `HudChat.gfx` refait avec `hud/build.py`.
- **Barre des tours** : `Towers/TowerShop.cs` et `hud/AugmentPanel.as`. Clic sur une tour, clic au sol ; clic droit pour la lâcher, `B` cache la barre. Le film demande (`!td shop list n`, `about n`, `aim n x y format`, `put n x y format`) et le serveur répond : `[TDA]shop|n|icône|prix`, `purse|bits|nombre` (ce que le joueur peut payer), `ring|libre|largeur|haut|bas|pied` (millièmes de la hauteur de l'écran), `shopsay|refus`, `shopdone`, `shopflip`.
  Le client perd des lignes au-delà d'environ huit à la fois : la liste part par quatre.
- **Le reste du moteur** : `Engine` (monde, personnages, déplacement, combat, envoi de paquets, journal).

Les deux joueurs sont dans l'équipe `Order`, les ennemis dans `Chaos`, en coop comme en 1v1.

## L'unité des joueurs

Tous les joueurs dirigent la même unité basique, sans attaque, sans sort, sans niveau, sans boutique, que rien n'attaque. Le client n'accepte qu'un champion par siège : `Hero/PlayerUnit.cs`
impose le même à tous (le lanceur et la liste des joueurs n'en choisissent plus) et lui donne le modèle et les cases vides de l'unité.
`150/tools/towerdefense/unite.py` met dans la copie du client son portrait, son nom et son écran de chargement ; il nomme les mêmes `Seat` et `Skin`.
`TowerDefensePlayer.Champion` reste le nom de cette unité dans le code.

## Points, paris, réactions, grades

Quatre mécaniques, chacune dans un fichier sans dépendance au moteur ; `AMBERLINE_TD_WITHOUT="spots,mutations,reactions,ranks"` coupe celles qu'on nomme, `AMBERLINE_TD_SEED=n` rejoue le même tirage (`Shared/TdFeatures.cs`).

- **Points de puissance** (`Towers/PowerSpots.cs`) : un point de chaque sorte (dégâts, cadence, portée) au bord de chaque chemin utilisé, à la même distance sur tous. `TowersModule.MarkSpots` les tire et les marque, `Tower.Spot` retient celui d'une tour. En coop, un joueur peut prendre celui d'un autre chemin ; en 1 contre 1, seuls ceux de son chemin comptent pour lui (`TowersModule.SpotAt`), et il ne peut pas construire sur ceux de l'adversaire (`PowerSpots.Blocks`).
- **Paris** (`Rules/TdMutations.cs`) : dès la vague 11, une vague sur trois hors boss est proposée avec une mutation. `TdMatch` envoie `TdMutationOffered` au début de la vague d'avant, attend `AnswerMutation`, puis envoie `TdMutationSettled`. En coop il faut l'accord de tous ; sans réponse au départ de la vague, c'est non. Les envois du 1 contre 1 ne mutent pas.
- **Réactions** (`Towers/Reactions.cs`) : `Afflictions` retient quelle tour ralentit, brûle ou étourdit. Une fusion compte pour une tour (`Tower.Root`).
- **Grades** (`Towers/TowerRanks.cs`) : `Tower.Waves` avance à chaque `WaveEnded` si la tour a déjà agi. Les bonus se posent après ceux des branches et des fusions (`TowersModule.Refresh`).

Ce qu'elles ajoutent aux tours est repris sur la vie des vagues (`TdBalance.RanksAndSpots`) : si l'une change, remesurer au simulateur.
Une carte seule se place à gauche et laisse construire pendant qu'elle attend ; `[TDA]shopsay|texte|1` écrit une bonne nouvelle en vert.

## Essayer

La carte fabriquée est dans les fichiers du projet : `/mnt/project-files/tower-defense/carte/Map3-cercles.zip` (aussi `Map3-vallees.zip` et `Map3-carrefour.zip`). La dézipper à la place de `LEVELS/Map3` dans une copie du client ET dans
une copie des données du serveur (`GAME_DATA_ROOT`), puis lancer avec `--map-id 3` et `AMBERLINE_TD=1`.
`AMBERLINE_TD_DEMO=1` ajoute une file d'ennemis sans fin et des tours simples (`Shared/DemoModule.cs`), pour travailler avant que les règles existent.

## Connu, pas encore réglé

- La carte 3 joue encore une partie des règles ARAM. Réglé : or de départ (650) et or passif (0) par la carte, annonces de l'ARAM.
- Les nexus sont vivants (PV du tutoriel) et attaquables ; leur destruction n'est pas reliée à la fin de partie.
- `ShowLine` : le client garde le premier texte d'une ligne, chaque changement est donc une nouvelle ligne et affiche « Quest Received! ». Pour ce qui change souvent, `ShowStatus`.
- Un siège de robot ne joue pas : son champion reste sur sa voie.
