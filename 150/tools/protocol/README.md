# Portage 1.0.0.150 : outils d'analyse du protocole

Exes comparés : `League of Legends.exe` 132 (celui d'Amberline 132, 8 937 984 octets) et 150 (release live 0.0.0.133, 9 725 800 octets).

- `switches.py exe [min]` : grandes tables de saut (switch sur un octet).
- `xref.py exe "chaîne"` : adresse d'une chaîne et du code qui la pousse.
- `dumpswitch.py exe jmpVA` : instructions avant le saut (base soustraite, borne).
- `cases.py` : opcode -> adresse du gestionnaire, pour un switch.
- `align.py` : alignement ordonné 132 -> 150 par signature des gestionnaires (chaînes, constantes, appelés sur 2 niveaux).

Switch des paquets reçus par le client (« world switch ») :
- 132 : `0x7fafba`, opcode = mot à [ebp+8], 2..0xF5, index `0x7fe988`, table `0x7fe7e8`, défaut `0x7fafe7`.
- 150 : `0x82344e`, 2..0xEC, index `0x827288`, table `0x8270e0`, défaut `0x823556`.

Résultat brut : `world-switch-132-to-150.txt` (89 appariés, 16 seulement en 132, 19 seulement en 150).
Ancres vérifiées par les chaînes : StartSpawn 0x66 -> 0x5F, arrêt « Received command to shut down. » 0xF5 -> 0xE2.
Les autres lignes ne sont PAS vérifiées (scores de ressemblance faibles, 0,2 à 0,6).

`../archive/` : lecture de l'archive RADS de PixelButts par requêtes partielles (`rads.py`, `rlsm.py`, `bulk.py`).

## Contrôle des octets émis (`wirecheck.py`)

`Amberline.Tools match --seed 1 --minutes 3 --speed max --map-id <1|3|8|10> --wire150 <fichier>` écrit chaque paquet envoyé aux
joueurs tel que le client 1.0.0.150 le reçoit (après `Patch150Wire.ToClient`, que la partie sans client n'appelle pas autrement).
`python3 wirecheck.py <fichiers>` compare chaque paquet à ce que lit le lecteur de l'exe 150 (table `READERS` : taille ou
parcours de structure, avec l'adresse du lecteur). Un paquet plus court que ce que lit le client, ou un opcode sans lecteur
relu, fait échouer le contrôle. À lancer sur les quatre cartes avant de sortir une version.

`match --inject150 <fichier>` fait envoyer par les sièges des paquets client au format 150 (une ligne : secondes de jeu, siège,
canal, octets en hexadécimal, `{hero}` = net id du héros du siège) ; ils passent par `Patch150Wire.FromClient` comme ceux d'un vrai
client, et `<fichier>.result` dit ce que la session a répondu. `humans150.inj` contient les paquets que seul un joueur envoie
(montée de sort, emotes, pings, chat équipe et tous, achats jusqu'à inventaire plein, échange, vente, sorts, pause, reprise,
reddition tôt puis vote à 21 minutes) ; avec `--reconnect-seat 5 --reconnect-at 200 --minutes 22`, leurs réponses passent dans `wirecheck.py`.

`practice150.inj` : toutes les commandes du practice tool (PracticeTool, siège 0, de 100 s à 209 s : /help, or, niveau, objets, mannequins,
/summoner, /champ, /tp, vision, tourelles, vagues, camps). `match --seed 1 --minutes 4 --inject150 practice150.inj --wire150 <fichier>`
puis `wirecheck.py <fichier>` : 0 défaut le 19/12. Paquets que seules ces commandes produisent : SpawnPet 0x36, MapPing 0x3F,
LevelUpSpell 0x58, ChangeCharacterData 0x94 ; ChangeSlotSpellData 0x17 (/summoner) et 0x94 (/champ) ont une règle de structure.

