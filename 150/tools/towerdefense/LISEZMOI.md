# Cartes de tower defense pour le client 1.0.0.150

Projet personnel, hors serveur en ligne : rien ici ne va dans `port/150` ni dans une version publiée.

- `nvr.py` : lit et écrit le décor `room.nvr` 9.1.
- `kits.py LEVELS/Map1 kits1.pkl` : découpe les bosquets de la Faille. `props.py LEVELS/Map1 props1.pkl` : isole les objets (torches, braseros, rochers, maisons).
- `plans.py` : les plans (chemins, zones, position des objets). `build.py` : fabrique le dossier de carte complet, ou une image avec `--image`.

- `unite.py <copie du client>` : portrait, nom et écran de chargement de l'unité des joueurs. À passer après `pack.py`.

    python3 build.py <LEVELS du client> kits1.pkl cercles sortie/Map3

Le dossier produit remplace `LEVELS/Map3` dans une COPIE du client et dans la copie des données du serveur ; on lance avec `--map-id 3` et `AMBERLINE_TD=1`.
`TowerDefense.txt`, dans ce dossier, donne les chemins (un par ligne, un point tous les 200).

Pièges : la minicarte et la taille du niveau restent celles de Map3 ; les textures de Map1 et de Map3 portent parfois le même nom à la casse près ;
la copie du client faite de liens durs ne doit jamais être écrite sur place.
