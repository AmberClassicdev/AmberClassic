# Tower defense : interfaces communes

Projet personnel, hors serveur en ligne. Rien ne tourne sans `AMBERLINE_TD=1`.

## Qui possède quoi

| Dossier | Fil |
|---|---|
| `Shared/`, `TowerDefenseSetup.cs`, `150/tools/towerdefense/`, raccord dans `ProductionMatchComposition.cs` | carte et assemblage |
| `Rules/` : vagues, ennemis, boss, vies, or gagné, difficultés, coop, 1v1, fin de partie | règles |
| `Towers/` : pose, cible, sorts, améliorations, vente | tours |
| `Hero/` : champion du joueur, équilibrage, objets, augments | champion |

On ne modifie que son dossier. Pour changer `Shared/`, demander au fil « carte et assemblage ».
Chacun travaille sur sa propre branche, partie de `claude/project-thread-90aixa` ; le fil « carte et assemblage » fusionne.
L'ajout de votre module à la liste de `TowerDefenseSetup.Create` se fait dans votre branche : c'est la seule ligne permise hors de votre dossier.

## Brancher une part

Une classe `ITowerDefenseModule` par part : `Start(game)` une fois, champions présents ; `Tick(now)` à chaque pas (30 par seconde). Ordre : règles, tours, champion.
La logique pure (chiffres, tables, équilibrage) reste dans des classes sans dépendance au moteur, pour être testée seule.

## `ITowerDefenseGame` (`Shared/Contracts.cs`)

- **Trajet** : `Map.Lanes[i]` : `Path`, `Total`, `At(distance)`, `Hero`, `Nexus`. Deux voies, une par joueur ; la gauche est la 0.
- **Ennemis** : `Enemies`, le plus avancé en premier, avec `Progress` (distance parcourue). `Spawn(TowerDefenseSpawn)` : modèle, voie, PV, vitesse, armures, vies perdues, prime, départ en cours de route. Le jeu les fait marcher et les relance après un étourdissement ou une projection.
- **Pose** : `Map.CanBuild(point, rayon)` et `Map.ZoneAt(point)`. Les autres tours sont à vérifier par `Towers/`, qui tient aussi la liste `Towers`.
- **Or** : c'est l'or du champion, affiché par le client. `Gold`, `TrySpend`, `Give`, et rien d'autre. La prime d'un ennemi n'est pas versée toute seule : c'est aux règles.
- **Vies, vagues, fin** : tenues par les règles, qui appellent `RaiseWaveStarted/Ended` et `RaiseGameEnded`. Tout le monde écoute `WaveStarted`, `WaveEnded`, `GameEnded`.
- **Combat** : `EnemyKilled(ennemi, tueur)`, `EnemyLeaked(ennemi)`, `EnemyDamaged(ennemi, source, montant, Champion|Tower|Other)`.
- **Texte à droite de l'écran** : `ShowLine(clé, titre, détail)`. Clés 0 à 9 règles, 10 à 19 tours, 20 à 29 champion. Les textes partent tels quels au client.
- **Cartes à choisir** : `Ask(joueur, this, titre, 1 à 3 cartes, choix => …)` et `Withdraw`. Un seul panneau par écran : les questions des différentes parts attendent leur tour. Il faut le film du chat modifié (`150/tools/towerdefense/hud`, copie prête : `/mnt/project-files/tower-defense/champion/HudChat.gfx`, à poser dans `DATA/Menu` de la copie du client).
- **Le reste du moteur** : `Engine` (monde, personnages, déplacement, combat, envoi de paquets, journal).

Les deux joueurs sont dans l'équipe `Order`, les ennemis dans `Chaos`, en coop comme en 1v1.

## Essayer

La carte fabriquée est dans les fichiers du projet : `/mnt/project-files/tower-defense/carte/Map3-cercles.zip`. La dézipper à la place de `LEVELS/Map3` dans une copie du client ET dans
une copie des données du serveur (`GAME_DATA_ROOT`), puis lancer avec `--map-id 3` et `AMBERLINE_TD=1`.
`AMBERLINE_TD_DEMO=1` ajoute une file d'ennemis sans fin et des tours simples (`Shared/DemoModule.cs`), pour travailler avant que les règles existent.

## Connu, pas encore réglé

- La carte 3 joue les règles ARAM (1375 or au départ, or passif, objets de départ, pas de rappel) : à neutraliser.
- Les nexus sont vivants (PV du tutoriel) et attaquables ; leur destruction n'est pas reliée à la fin de partie.
- Le second joueur n'est pas encore placé sur la voie de droite.
