# Protocole de jeu 1.0.0.132 -> 1.0.0.150

Comparaison statique des deux `League of Legends.exe` (132 : md5 d00b5d31fd53f5a28ec2d7e8841e0122,
150 : md5 36cc42353916738937185998666ca3ac). Scripts et sorties brutes : `analysis150/`.

Niveaux de preuve utilisés ci-dessous :
- **exact** : opcode lu dans le foncteur `OnNetworkRegister<PKT_X_s>` (nom du paquet dans le RTTI) ;
- **switch** : case du switch des paquets « monde », appariée par alignement, chaînes et champs lus ;
- **lu** : format relu dans le handler 150 ;
- **à vérifier** : déduit sans preuve directe, à confirmer en jeu.

## Canaux hors énumération

Canal 0 (RegistryAdd 0x00, RegistryRemove 0x01, SetLocalClientId 0x78) et canal 6 (0x64-0x67 :
RequestJoinTeam, RequestReskin, RequestRename, TeamRosterUpdate) gardent leurs numéros (le switch
du chargement compare toujours 0x64..0x67 en 150).

## Paquets serveur -> client utilisés par le serveur

| Paquet | 132 | 150 | Preuve | Format 150 |
|---|---|---|---|---|
| BasicAttack | 0D | 0C | exact | inchangé |
| BasicAttackPos | 1D | 1A | exact | inchangé |
| RemoveItemAns | 0B | 0B | exact | inchangé |
| UpgradeSpellAns | 18 | 15 | exact | inchangé |
| ChangeSlotSpellType/Name/Icon/OffsetTarget | 1A/35/36/37 | 17 ChangeSlotSpellData | exact | voir plus bas |
| ForceDead | 1E | 1B | exact | inchangé |
| BuffUpdateCount | 1F | 1C | exact | inchangé |
| SetAutocast | 22 | 1F | exact | voir plus bas |
| DeathRecap | 24 | 21 | exact | non relu |
| MoveCameraToPoint | 27 | 24 | exact | inchangé |
| LineMissileHitList | 28 | 25 | exact | inchangé |
| StopAnimation | 2B | 28 | exact | voir plus bas |
| AvatarInfo | 2C | 29 | exact | 535 octets (1 octet ajouté à la fin) |
| DampenerState | 2D | 2A | exact | voir plus bas |
| BuffReplace | 32 | 2F | exact | inchangé |
| PopCharacterFade | 34 | 31 | exact | inchangé |
| InstantStopAttack | 39 | 33 | exact | inchangé |
| LeaveLocalVisibility | 3A | 34 | exact | inchangé |
| SpawnPet | 3C | 36 | switch (case 0x36 de 0x8233b0), lu | `[op][pet @1][propriétaire @5][node @9]...` : les deux netid sont inversés par rapport au 132 ; l'icône de minicarte (132 : octet @0x12F) devient le bit 2 des drapeaux @0x10E ; le reste aux offsets 132 |
| MissileReplication | 41 | 3A | exact + switch | voir plus bas |
| SwapItemAns | 45 | 3D | exact | inchangé |
| LevelUp | 46 | 3E | exact | inchangé |
| PlayEmote | 49 | 41 | exact | `[op][netid][emote u8]`, 6 octets |
| ClassicHeroStats | 4C | 44 | exact | inchangé |
| HeroReincarnate | 4E | 47 | exact | inchangé |
| FaceDirection | 54 | 4D | exact | `[op][netid][dir vec3 @5][flags u8 @17][temps f32 @18]`, 22 octets |
| LeaveVisibility | 55 | 4E | exact | inchangé |
| SetItem | 57 | 50 | exact | `[op][netid][itemId u32 @5][slot @9][count @10][charges @11]` |
| DestroyClientMissile | 5E | 57 | exact | inchangé |
| ChangeMissileTarget | (aucun ; numéro serveur F7) | EB | exact | nouveau en 150 : `[op][id du missile @1][id de l'unité visée @5, 0 = aucune][point f32 x, y, z @9]`, 21 octets. Gestionnaire 0x8fcc90 (enregistré sous l'id du missile, 0x8fe2bc) : setLastTargetInformation (0x8fbf20) puis méthode virtuelle +0xC0 du missile. Envoyé au demi-tour des haches de Draven (DravenR, LineMissileUsesAccelerationForBounce). |
| LevelUpSpell | 5F | 58 | exact | inchangé |
| NpcDie (héros) | 62 | 5B | exact | 17 octets (u32 @13 au lieu de u16+u8) |
| ApplyDamage | 69 | 62 | exact | octet @5 : bits 0-2 résultat, bits 4-5 type de dégâts (0 physique, 1 magique, 2 brut), lus par 0x925900 ; le serveur 132 les laissait à 0. Rempli (CombatPackets.WithDamageType) |
| ModifyShield | 6A | 63 | exact | inchangé |
| PopCharacterData | 6B | 64 | exact | 9 octets inchangés. PopAllCharacterData (le 6B de 5 octets du 132) a son propre opcode C5 en 150 (0x814a20) |
| AiSetTarget | 6E | 67 | exact | inchangé |
| SetAnimStates | 6F | 68 | exact, lu | inchangé : `[op][netid][compte u8 @5]` puis paires de chaînes `{i32 taille, octets}` (handler 0x812b70) |
| ChainMissileSync | 70 | 69 | exact | inchangé (ONR) |
| BuyItemAns | 73 | 6C | exact, lu | `[op][netid][itemId u32 @5][slot @9][count @10][bits @11 : 0x40 = annonce ItemCallout]` (0x921510). Le 132 annonçait chaque achat (0x8802c0) : le serveur met 0x40 à chaque achat. Le 150 n'a plus d'usage à l'achat (132 : @11 non nul = sort de l'objet lancé et RemoveItemReq envoyé par le client) : un achat utilisé tout de suite (emplacement 7) n'est pas envoyé (Patch150Shop) |
| PauseAnimation | 75 | 6E | exact | inchangé |
| SetCameraPosition | 77 | 70 | exact | inchangé |
| BuffRemove2 | 80 | 79 | exact | `[op][netid][slot @5][nameHash @6][packageHash @10]`, 14 octets |
| SetCooldown | 8B | 83 | exact | octet @5 : bits 0-5 emplacement, bit 6 livre d'invocateur, bit 7 voix « prêt » (0x91c450 -> 0x8eec60) ; le 132 met l'invocateur en bit 7. Traduit ; emplacement > 63 non envoyé |
| BuildingDie | 8F | 87 | exact | inchangé |
| ChangePARColorOverride | 9A | 90 | exact | inchangé |
| ChangeCharacterVoice | 9F | 93 | exact | inchangé |
| ChangeCharacterData | A0 | 94 | exact | inchangé |
| SetGreyscaleEnabledWhenDead | B3 | A6 | exact | inchangé |
| NpcDie | A7 | 9B | exact | 17 octets (comme 5B) |
| UseItemAns | A8 | 9C | exact | inchangé |
| PlayAnimation | B9 | AD | exact | inchangé |
| PushCharacterFade | BB | AF | exact | inchangé |
| CastSpellAns | BE | B2 | exact | `[op][netid][syncId i32 @5][flags u8 @9][SpellCastInfo @10]` ; SpellCastInfo inchangé. @9 bit0 = isEndCharge (RiotZed 4.17) : 0x8146c0 n'applique alors la réponse que si le héros charge encore ce sort, sinon il l'ignore ; 0 = réponse toujours appliquée. Le serveur envoie 0 (aussi pour le tir de Varus Q, écart possible : d'après le client, la réponse de fin de charge doit porter le sort qui charge, VarusQ ; pas de trafic retail pour le confirmer) |
| BuffAdd2 | C0 | B4 | exact | `... [nameHash @9][packageHash @13][running @17][duration @21][caster @25]`, 29 octets |
| WaypointList | C2 | B6 | exact | inchangé |
| AiSetTargetHero | C9 | BD | exact | inchangé |
| ShowHealthBar | D8 | CB | exact | `[op][netid][flags @5 : bit0 show, bit1 change][u8 @6][u32 @7]`, 11 octets ; @6 (type de barre) et @7 (joueur visé, 0 = tous) ne sont lus que si bit1 (0x815700) : le serveur envoie bit1 = 0, donc zéro est exact |
| EnterTeamVisibility | EF | DD | exact | inchangé |
| LeaveTeamVisibility | F0 | DE | exact | inchangé |
| UnitApplyHeal | 85 | supprimé | exact | — |
| UnitTargetableStatusChanged | F4 | supprimé | exact | remplacé par la réplication (voir plus bas) |
| EnterVisibility | C3 | B7 | switch | voir plus bas |
| EnterLocalVisibility | B6 | AB | switch | voir plus bas |

Paquets du switch « monde » (même format sauf mention) : DisplayLocalizedTutorialChatText 02->02,
SwitchNexusesToIdleParticles 04->04, Resume 0A->0A, ReconnectAck 10->0F, EndSpawn 12->11,
DisplayFloatingText 1C->19, UnitAddGold 25->22, AddUnitPerceptionBubble 26->23 (format changé),
RemovePerceptionBubble 38->32, FXKill 3D->37, MapPing 47->3F (format changé), OnEventWorld 4B->43,
CreateHero 50->49 (format changé), SynchVersionS2C 58->51 (format changé), WaypointGroup 65->5E (entrées changées),
StartSpawn 66->5F, CreateNeutral 67->60 (format changé), WaypointGroupWithSpeed 68->61 (entrées changées), StartGame 60->59,
FadeOutMainSfx 63->5C, SetSpellData 74->6D, SetNexusSkin 78->71, SyncSimTimeFinal 7A->73,
AddPerceptionBubble 7C->75 (format changé), LockCamera 7D->76, SpawnMinion 81->7A (format changé),
ToggleFoW 83->7C, ToolTipVars 84->7D, SetInputLockingFlag 8A->82, FXCreateGroup 8D->85,
QueryStatusAns 8E->86, HandleQuestUpdate 91->89, WorldSendGameNumber 99->8F (format changé),
PingLoadInfo 9E->92, PlayerExited A1->95 (format changé), CreateTurret A6->9A (format changé), Pause AA->9E,
OnEntityEvent AC->A0, SurrenderStatus AE->A2 (format changé), OpenAFKWarningMessage C1->B5,
DisableHUDForEndOfGame C5->B9, GameClock CA->BE, SyncMissionStartTime CB->BF, NeutralCampEmpty CC->C0,
OnReplication CD->C1 (6 ensembles), EndOfGameEvent CE->C2, EndGame CF->C3, SurrenderVote D3->C6,
FadeMinions D5->C8, SpawnLevelProp DA->CD (format changé), CapturePropFlexValue DB->CE,
CapturePointEvent DC->CF, CapturePointValue DD->D0, SetGameScore DE->D1, RespawnPointCommand DF->D2,
UnitChangeTeam E1->D4, UnitSetMinimapIcon E2->D5, IncrementPlayerScore E3->D6, IncrementPlayerStat E4->D7,
ColorRemapFX E5->D8, MusicCueCommand E6->D9.

## Formats changés (lu)

- **SynchVersionS2C** (0x51) : 4492 octets. [5] drapeaux (bit0 version OK), [6] map, [0xA] 12 joueurs de
  165 octets (l'ancien bloc de 159 + 6 octets nuls ; le -1 de fin est à 0x9F au lieu de 0x9B),
  version[256] @0x7C6 (« Version 1.0.0.150 [PUBLIC] »), mode[128] @0x8C6, noms/tags d'équipe
  25,7,25,7 @0x946/0x95F/0x966/0x97F, 1024 @0x986, 1024 @0xD86, u16 @0x1186, 4 octets @0x1188.
- **WorldSendGameNumber** (0x8F) : u64 @5, char[32] id de plateforme @0xD, chaîne @0x2D.
- **CreateHero** (0x49) : 200 octets : les 191 de 132, puis deathDurationRemaining f32 @0xBF, timeSinceDeath f32 @0xC3,
  bits @0xC7 (bits 0-2 état : 0 vivant, 1 zombie = octet +0x13 du héros, 2 mort : 0x80f760 appelle DoForceDead 0x916790,
  qui met l'octet mort +0x12, puis +0x18C = heure du jeu - @0xC3, +0x2E9C = @0xBF et l'animation « Death » ; bit 3
  changeHero d'après RiotZed 4.17, non lu ici). Le serveur remplit l'état depuis le monde (Patch150Units.HeroDeath :
  zombie = Yorick, mort = RespawnAt et DeathTime). Le NpcDie que la reconnexion envoie ensuite ne change plus rien : le
  handler 150 (0x91b6a0 -> 0x91af20) sort tout de suite si +0x12 est déjà mis. RiotZed 4.17 : les images clés retail
  envoient ces champs pour les héros morts, sans autre paquet de mort.
- **CreateTurret** (0x9A) : le client lit `[op][0][netid @5][node @9][nom char[64] @0xA]` (74 octets) ; le drapeau et
  IsTargetableToTeam de 132 ne sont plus lus, mais le serveur Riot les envoyait encore (79 octets, replays) : envoyé en 79.
- **SpawnMinion** (0x7A) : 168 octets : netid @5, node @9, pos @0xA, skinId @0x16, u32 @0x1A, u16 @0x1E
  (bits 0-8 équipe, bit 9 ignore collision, bit 10 et bit 11 stockés sur l'unité, bit 12 création par
  arbre de comportement), f32 taille de vision @0x24, nom @0x28, skin @0x68. Bit 10 : stocké à l'unité +0x336D (0x824d08), aucune lecture de ce champ dans l'exe 150 (seules
  des écritures : 0x9153f0, 0x914fcb) : sans effet visible côté client. Bit 11 -> +0x336E, lu en 0x80ecbf.
- **Numéros d'événement** (OnEventWorld 0x43, OnEvent 0xA0, récap de mort 0x21) : la liste EventDetailsList a changé
  (20 octets par id ; 132 0xadf7b0, 150 0xbbc4f8 lue par 0x97cc40). 150 ajoute OnDelete en tête (OnDie = 1), OnItemCallout
  après OnItemPurchased, OnCapturePointFiveCap avant OnVictoryPointThreshold1, et retire OnSurrenderCountDown (132 : 79).
  Donc 132 0-75 -> +1, 76-78 -> +2, 79 -> rien, 80-105 -> +1, 106-109 -> +2. Traduit par nom (table EventIds) ; le
  format de OnEventWorld (événement @5, source @6, paramètres @0xA) et de OnEvent (événement @5, paramètres @6) est
  inchangé. Tailles des paramètres : BaseParams 9 et ParamsDie 0x41 inchangés (champs de ParamsDie vérifiés dans la construction locale du 150, 0x91b100 : tueur @0, or @4, nombre d'aides @8, aides[12] @0xC, comme le 132) ; ParamsDamage 0x29 -> 0x24, ParamsHeal
  0x29 -> 0x1C, ParamsBuff 0x25 -> 0x18, ParamsChampionKillPre 0xD -> 0xA (le serveur n'envoie que Base, Die et Damage).
- **NPC_Die_EventHistory** (0x21, récap de mort) : type de source du tueur en octet @0xD (132 : u32), données @0xE
  `[u32 octets][u32 nombre][enregistrements]`. Enregistrement `[f32][u16][id][source u32][ParamsDamage 31 octets]` :
  autre u32 @0, physique @4, magique @8, brut @0xC, source d'événement u8 @0x10, hash de script @0x11, hash parent
  @0x15, lanceur parent @0x19, champ de bits u16 @0x1D (lu par TryCombineAmount 0x456da0). Traduit.
- **DisplayLocalizedTutorialChatText** (0x02) : inchangé, vérifié (clé localisée @5 dans les deux, 132 0x7fe163,
  150 0x826a0e).
- **DisplayFloatingText** (0x19) : mêmes offsets (cible @5, type @9, i32 @0xA, texte @0xE), mais l'énumération des
  types a changé. Les deux clients chargent un réglage par type depuis une table de 25 noms (132 0xad9518, 150
  0xbba1c0 = sections FLOATTEXT_ de GamePermanent.cfg). 132 : Damage, Heal, ManaHeal, ManaDamage, Dodge, Critical,
  GoldKill, GoldOther, HealthLoss, Special, Experience, Gold, Level, Invulnerable, SpellImmune, PhysicalImmune, Disable,
  SpellDamage, Damage2, Heal2, Critical2, Experience2, QuestReceived, QuestComplete, Score. 150 : Invulnerable, Special,
  Heal, ManaHeal, ManaDamage, Dodge, Critical, Experience, Gold, Level, Disable, QuestReceived, QuestComplete, Score,
  PhysicalDamage, MagicalDamage, TrueDamage, EnemyPhysicalDamage, EnemyMagicalDamage, EnemyTrueDamage, EnemyCritical,
  Countdown, LegacyDamage, LegacyCritical, Debug. Traduit par nom (Score 24 -> 13) ; un type sans équivalent n'est pas
  envoyé.
- **SpawnLevelProp** (0xCD) : 179 octets : équipe u16 @0x2E (au lieu de u32), donc octet de création @0x31, branche
  @0x32, Name @0x33, PropName @0x73 (132 : 0x33, 0x34, 0x35, 0x75). L'animation de prop (DB->CE) lit les mêmes offsets.
- **CreateNeutral** (0x60) : 330 octets : celui de 132 jusqu'au numéro de groupe @0x13E, puis BuffSide i32 @0x142 et
  RevealEvent i32 @0x146 (l'octet d'arbre de comportement de 132 n'est plus lu). Les deux vont au camp du groupe
  (0x9286c0 -> 0x9285b0, camp +0x150 / +0x154). Un camp existant ne prend BuffSide que s'il est non nul et RevealEvent
  que s'il est différent de 0x42. Quand le camp se vide (NeutralCampEmpty, 0x865590), le client joue RevealEvent s'il
  n'est pas 0x42, sinon Interactive3DRevealEnemyBuffSteal (0x2C) si BuffSide est l'équipe du héros local, sinon
  Interactive3DClearNeutralCamp (0x41) si BuffSide vaut 0. Table des VO Interactive (0x4ff000-0x501500) : 0x2A
  RevealEnemyWormKill, 0x2B RevealEnemyDragonKill, 0x42 = aucun (constructeur 0x928540, paquet de camp 0xE6).
  Envoyé : les valeurs du script de niveau 150 Map1 (GroupBuffSide : camps 1 et 4 = 100, 7 et 10 = 200 ; RevealEvent :
  camp 6 VO_INTERACTIVE_REVEAL_ENEMY_DRAGON_KILL -> 0x2B, camp 12 ..._NASHOR_KILL -> 0x2A ; le reste 0 / 0x42). Le
  serveur 4.17 de Riot envoyait aussi 43 et 42 pour ces deux camps (RiotZed, maps.cpp).
- **AddPerceptionBubble** (0x75) : 41 octets : type @5, clientNetId @9, rayon @13, pos @17, durée @29,
  id @33, drapeaux u32 @37 (seul le bit 0 est lu). AddUnitPerceptionBubble (0x23) : 33 octets : type @5,
  clientNetId @9, rayon @13, unité @17, durée @21, id @25, drapeaux @29.
- **EnterVisibility / EnterLocalVisibility** (0xB7 / 0xAB) : `[op][netid][u16 bits 0-10 = L][L octets de
  paquets imbriqués {u16 taille, octets}]` puis l'ancien corps ; avec L = 0, l'ancien corps décalé de 2.
- **MissileReplication** (0x3A) : vérifié dans les deux exe (19/12). 132 : vitesse @0x59 (lue seulement par
  obj_SpellLineMissile, 0x864750 -> +0x38C), lifePercentage @0x5D (0x862c50 -> +0x300, juste après le point de départ),
  bounced @0x61, SpellCastInfo @0x62. 150 : timeFromCreation @0x59 (nouveau), vitesse @0x5D (+0x314, tous les missiles),
  lifePercentage @0x61 (+0x30C, juste après le point de départ), bits @0x65 (bit 0 bounced), SpellCastInfo @0x66. Avec
  timeFromCreation = 0 le client crée le missile à sa position de lancement et ne le replace pas ; au-dessus de 0 il le place
  à la position du paquet (comme le 132 le faisait toujours), avance l'horloge de son effet et retire l'âge de sa durée.
  Mêmes noms et positions dans RiotZed 4.17. Le serveur insère l'âge à @0x59 (ReplicationDelivery.MissileAge, compté
  depuis la première réplication du missile, donc à un pas de simulation près). Correction du 19/12 : l'ancienne
  traduction insérait un zéro à @97, ce qui mettait la vitesse dans l'âge et un lifePercentage nul.
- **DampenerState** (0x2A) : 7 octets : `[op][netid][u16 : bits 0-14 secondes, bit 15 état]`.
- **StopAnimation** (0x28) : `[op][netid][drapeaux @5][nom d'animation C @6]` ; nom vide = ancien comportement.
- **SetAutocast** (0x1F) : `[op][netid][slot i8 @5][critSlot i8 @6]` ; le handler ignore toute valeur
  hors 0..51 (le -1 de 132 n'est plus appliqué par ce paquet).
- **ChangeSlotSpellData** (0x17) : `[op][netid][slot @5 : bits 0-5 slot, bit 6 sorts d'invocateur][type @6][données @7]` ;
  type 0 = type de ciblage (u8), 1 = nom de sort (chaîne C), 2 = f32 (nouveau), 3 = icône (u8), 4 = cible
  décalée (u32 netid).
- **FXCreateGroup** (0x85, lecteurs 0x98da10 / 0x98d930 / 0x98d6a0) : `[op][netid][nombre de groupes u8 @5]`, par groupe
  un en-tête de 19 octets (132 : 15) `[clé de paquet u32][hash d'effet][flags u16][hash d'os cible][hash d'os][nombre u8]`,
  par effet 56 octets (132 : 52) `[cible][id d'effet][lien][4e id @0xC][position @0x10][position cible @0x18]
  [position propriétaire @0x20][orientation @0x28][temps f32 @0x34]`. La clé de paquet choisit le paquet de ressources où
  le nom de fichier de la particule est cherché (0x98d842 : table du gestionnaire à +0x30, clé inconnue = paquet partagé à
  +0x50). Le paquet partagé liste Data/Particles (0x76ae30) ; le paquet d'un personnage liste ses dossiers
  Data/Characters/<nom>/Skins/Base et Skins/Skin<NN> (0x769ff0) et retombe sur le partagé (0x53f12a). Clé d'un personnage :
  hachage de « [Character] » + nom + numéro de skin sur deux chiffres, en minuscules, `h = h * 0x1003F + c` (0x76a7a0).
  Le serveur envoie la clé du personnage pour les particules de ces dossiers (Ahri, Elise et ses araignées, Kha'Zix,
  Nidalee), 0 sinon (Patch150Units.FxPackage). Flags : le créateur d'effet du 150 (0x9a0360) teste 0x20, 0x80, 8, 4, 0x100, 0x40, 8, 1 ;
  celui du 132 (0x821641) teste 0x20, 8, 4, 0x100, 0x40, 8, 1 dans le même ordre : mêmes bits, 0x80 est nouveau en 150
  (le serveur ne l'envoie pas). Non vu en jeu.
- **ChangeSlotSpellData type 1** : un nom sans fiche de sort dans le client lève une exception C++ (0x90d810). Le serveur
  n'envoie pas un tel nom (Patch150Units.ClientLacksSpell) et l'écrit au journal.

- **MapPing** (0x3F) : 22 octets, position 2D : `[op][émetteur][x,z @5][cible @13][src @17][drapeaux @21]`.
  Catégorie (bits 0-3) renumérotée : 132 0 normal, 1 danger (0x7bc3e0 / 0x7bc3b0) ; 150 : fabrique 0x508fb0 (0 Command,
  1 Charge, 2 Danger, 3 MIA, 4 OnMyWay, 5 GetBack, 6 ComeHere), touche normale 0 (0x83c4d0), touche danger 5 (0x83c390) ; sans
  le drapeau +0x1FC du héros local, 0x89f1d0 ramène tout sauf 0 et 5 à 0 (2 à 5). Le serveur envoie 1 -> 5. Bit 7 (VO) nouveau, laissé à 0.
  Dans l'autre sens (C2S 0x54, 18 octets, 0x98a520 : x @5, z @9, cible @13, catégorie @17) la touche danger envoie 5 (0x83c3e9) :
  `Patch150Shop.PingCategoryFromClient` rend 5 -> 1 (avant : le ping danger du client 150 était refusé par le serveur). Les
  catégories 1 à 4 et 6 ne partent que si le drapeau +0x1FC est mis ; seule écriture trouvée : le 0 du constructeur (0x8a077c).
  Elles restent refusées par le serveur.
- **WaypointGroup** (0x5E) et **WaypointGroupWithSpeed** (0x61) : en-tête du groupe inchangé (`[op][u32][syncId @5][nb i16 @9]`),
  mais l'en-tête de chaque entrée passe d'un u32 (132 : nombre de points = bits 16-22, téléport = bit 0) à un octet
  (150 0x4c0cb6 / 0x4c0fa8 : nombre = octet >> 1, téléport = bit 0, assert « size < 128 »). La suite de l'entrée (netid, id de
  téléport, paramètres de vitesse, points compressés) est inchangée. Même changement pour l'entrée de route ou de dash du bloc de
  mouvement d'EnterVisibility. `Patch150Movement` convertit ; avant, toute route, tout dash et tout téléport étaient mal lus.
  C2S 0x54 : 18 octets.
- **SurrenderStatus** (0xA2) : `[op][netid][raison u8 @5][pour u8 @6][contre u8 @7][équipe u32 @8]`
  : vérifié. Le case 132 (0x7fdf29) range @9, @10, équipe @11 aux mêmes places de l'événement que le case 150
  (0x8267dc) range @6, @7, équipe @8. Raisons : mêmes valeurs 0-4 (0 FailedVotes, 1 TooEarly, 2 Spam, 3 VoteAlready,
  4 Agreed : mêmes noms d'événement des deux côtés, numéros 132 0x50/0x51/0x53/0x4E/0x52, 150 0x51/0x52/0x54/0x50/0x53). NeutralCampEmpty (0xC0) : format inchangé (@5 tueur, @9 camp, @0xD drapeau).

## Réplication (OnReplication 0xC1)

En-tête inchangé (`[op][0][syncId u32 @5][compte u8 @9]`, puis par unité `[masque u8][netid u32]`,
puis par ensemble `[u32 bits][valeurs]`). 150 a 6 ensembles (5 en 132) ; le client les lit dans l'ordre
des bits 0x01, 0x02, 0x04, 0x08, **0x20, 0x10**. Un nom répété dans une table garde son premier index.

- Héros : ensemble 0 = mGold, mCanCastBits1, mCanCastBits2, **mEvolvePoints, mEvolveFlag**, ManaCost_0-3,
  **ManaCost_Ex0-7** ; ensemble 1 = ActionState, MagicImmune, IsInvulnerable, IsPhysicalImmune, mBaseAttackDamage,
  mBaseAbilityDamage, mDodge, mCrit, mArmor, mSpellBlock, mHPRegenRate, mPARRegenRate, mAttackRange,
  mFlatPhysicalDamageMod, mPercentPhysicalDamageMod, mFlatMagicDamageMod, mFlatMagicReduction,
  mPercentMagicReduction, mAttackSpeedMod, mFlatCastRangeMod, mPercentCooldownMod, **mPassiveCooldownEndTime,
  mPassiveCooldownTotalTime**, mFlatArmorPenetration, mPercentArmorPenetration, mFlatMagicPenetration,
  mPercentMagicPenetration, mPercentLifeStealMod, mPercentSpellVampMod ; ensemble 2 vide (132 : IsPhysicalImmune,
  IsMagicImmune) ; ensemble 3 = mHP, mMP, mMaxHP, mMaxMP, mExp, **mLifetime, mMaxLifetime, mLifetimeTicks**,
  mFlatBubbleRadiusMod, mPercentBubbleRadiusMod, mMoveSpeed, mCrit (échelle du modèle), **mPathfindingRadiusMod**,
  mLevelRef, mNumNeutralMinionsKilled, **mIsTargetable, mIsTargetableToTeamFlags**.
- Sbire : ensemble 1 = mHP, mMP, mMaxHP, mMaxMP, **mLifetime, mMaxLifetime, mLifetimeTicks**, ActionState,
  MagicImmune, IsInvulnerable, IsPhysicalImmune, puis les stats de 132 ; ensemble 3 = mFlatBubbleRadiusMod,
  mPercentBubbleRadiusMod, mMoveSpeed, mCrit, **mIsTargetable, mIsTargetableToTeamFlags**.
- Tourelle : ensemble 1 **réordonné** = mHP, mMaxHP, ActionState, MagicImmune, IsInvulnerable, IsPhysicalImmune,
  mBaseAttackDamage, mArmor, mSpellBlock, mAttackSpeedMod, mFlatPhysicalDamageMod, mPercentPhysicalDamageMod,
  mFlatMagicDamageMod, mHPRegenRate ; ensemble 3 = bulles, mMoveSpeed, mCrit ; **ensemble 5** = mIsTargetable,
  mIsTargetableToTeamFlags.
- Bâtiments (obj_HQ 0x9396a0, obj_Barracks 0x93c5f0, obj_BarracksDampener 0x93f520) : ensemble 1 inchangé (mHP 0,
  IsInvulnerable 1, 0x93b4c0 ; 132 0x874820) ; **ensemble 5** = mIsTargetable 0, mIsTargetableToTeamFlags 1 (0x925120 avec 0x20).
  Pas de paquet de création : net id 0xFFxxxxxx.
- LevelPropAI (SpawnLevelProp branche 0, 0x91f110) : ensemble 1 = mHP, mMaxHP, IsInvulnerable ; ensemble 3 = bulles, mMoveSpeed,
  mCrit, **mIsTargetable 4, mIsTargetableToTeamFlags 5** (132 : les mêmes sans les deux derniers).
- Lecture (relue le 19/12) : 4 octets bruts par bit (aucun codage par type, AddVar ne garde que nom et offset) ; le client saute
  4 + 4 × popcount par ensemble (0x971890) et ignore les bits au-delà de sa table (0x922b60) et les ensembles qu'il n'a pas.
  **syncId** : par unité et par ensemble, appliqué seulement s'il dépasse celui gardé (0x4bc9c0), remis à 0 à la création.
  Patch150Units renumérote donc (`NextSync`) : le syncId du serveur, sauf s'il a déjà été pris, alors le suivant ; les 0xF4
  convertis prennent le suivant (avant : syncId 1, ignoré par le client dès le premier bloc de stats).
- Héros 132, ensemble 0 : ManaCost_42-49 aux bits 7-14 (mêmes emplacements de sorts 0x2A+ que ManaCost_Ex0-7 du 150, bits 9-16),
  ManaCost_52-55 aux bits 15-18 (supprimés en 150). Le serveur n'envoie que ManaCost_0-3 et utilise 7-8 pour l'évolution.

## Évolution des sorts (Kha'Zix)

- Requête : NPC_UpgradeSpellReq **0x38** (132 0x3E), 7 octets `[op][netid][slot u8][évolution u8]`. La touche de
  montée de niveau envoie l'octet 6 à 0 (0x911010) ; la touche d'évolution (0x8b20a0) l'envoie à 1, seulement si
  `mEvolvePoints` > 0, slot <= 3 et le bit du slot pas encore mis dans `mEvolveFlag` (test 0x9157b0 sur [héros+0x3328]).
- Réplication : `mEvolvePoints` (héros +0x3318, entier, points restants) et `mEvolveFlag` (+0x3328, un bit par slot
  évolué), CLIENT_ONLY bits 3 et 4.
- Aucun autre paquet : le client ne reçoit pas de réponse à l'évolution, il lit les deux champs. Le client 150 n'a aucun
  code de jeu pour gagner des points (description de KhazixR : « chaque rang permet d'évoluer une compétence ») : c'est
  aux scripts de les donner.
- Serveur : `Entity.EvolvePoints`/`EvolveFlags`, `SpellSystem.Evolve`/`AddEvolvePoints`, `CombatPackets.HeroEvolve`
  (bits 132 inutilisés 7 et 8, que Patch150Wire place en 3 et 4), natifs de script `BBAddEvolvePoints` et
  `BBIsSpellEvolved` (non retail). Contrôles `protocol.150-evolve-*`.

## Paquets client -> serveur (taille 132 -> 150)

05->05 (9), 09->09 vente (6), 0A->0A, 17->14 QueryStatusReq (5), 19->16 (30->29), 20->1D (9),
23->20 échange (7), 30->2D caméra (34), 3E->38 UpgradeSpell (6->7, slot @5, évolution @6), 3F->39 UseObject (9),
4D->45 emote (9->6, emote u8 @5), 56->4F (5->17), 5A->53 (5), 5B->54 MapPing (22->18), 61->5A ouverture
boutique (5), 71->6A (10), 76->6F déplacement (en-tête 22->18 : point 2D, voir plus bas), 7B->74 (10, canal 4), 82->7B (13), 87->7F (10),
88->80 achat (9), 92->8A, 95->8C, A3->97 sort (34->26), A5->99 (5), AA->9E pause (14), AD->A1 reddition (6),
B1->A5 accusé de réplication (9), B8->AC (13), C6->BA SynchVersion (269->265, version @9), C7->BB
CharSelected (5), C8->BC, D6->C9 (5), D7->CA quête (10), E0->D3 (7), B7->AB triche (non vérifié).

**Ordre de déplacement** (C2S 0x6F, 132 0x76) : vérifié dans les deux exe (fonctions d'envoi d'ordre des deux clients). 132 :
`[op][netid][ordre u8 @5][x @6][y @0xA][z @0xE][cible @0x12]`, 22 octets, puis la trace de chemin du client. 150 : `[op][netid][ordre
u8 @5][x @6][z @0xA][cible @0xE]`, 18 octets, puis la trace (même nom de champs et mêmes offsets que IssueOrderReq de RiotZed 4.17,
`OrderInfo` avec un point 2D). `Patch150Wire.FromClient` insère un y nul en 0xA (corrigé le 19/12 : sans cela le serveur lisait la cible
comme z et la trace comme cible, tous les clics étaient faux).

**Chat** (canal 5) : l'enveloppe n'a pas d'opcode (client id u32 en tête) ; `Patch150Wire` ne la renumérote plus (avant : le premier
octet, l'id du client, passait par la table des opcodes, sans effet pour les id 0 à 11 mais perdu ou changé au-delà). Format de
l'enveloppe 150 non relu dans l'exe (risque faible, inchangé jusqu'en 4.x).

**PlayerExited** (S2C 0x95, 132 0xA1) : format changé ; le paquet est allongé à 10 octets (bit à 0), mais le champ @5 n'est pas converti (voir la fin du paragraphe). 150 lit `[netid du héros @5][bit 0 @9 showToEnemies]`
(« Attempting to show disconnect for player with NetID », même champs que PKT_S2C_Exit_s de RiotZed 4.17) et n'affiche la ligne que
si le bit diffère de « même équipe que le joueur local » ; 132 lisait l'id client @5. Le 150 cherche le héros par son netid (0x9848e0) : `LoadingPackets.PlayerExited` y met un id client, donc le 150 ne trouve pas le joueur et n'affiche rien (pas de plantage : il écrit « Attempting to show disconnect for player with NetID=... » et sort). Le serveur ne l'envoie qu'au flux spectateur (`DuelSession.Presence`, dans host/, partagé avec le 132) : à corriger quand le spectateur 150 sera traité.

**S2C_SetShopEnabled** (0xED, nouveau) : le gestionnaire ne fait que choisir le message affiché quand la boutique est indisponible
(« flash_itemshop_outofrange » si le bit 0 est mis, « flash_itemshop_disabled » sinon) et garde le bit ; aucun autre code ne lit ce
bit. La boutique marche sans ce paquet ; le serveur ne l'envoie pas.

### Envois du client relus (passe C2S, 19/12)

Inventaire : enveloppe de jeu 0x8c24b0 (19 appelants hors enveloppes virtuelles), appels directs [net+0x30] (net [0x2f2b14c]),
SendVariableSizeInternal 0x4e3210 (ordre), chat et canal 6 (objet [[0xaf3a1f8]+0x34], vtable +0x1c ; 132 +0x2c), anti-bot.
Corrigé dans `Patch150ClientPackets.cs` :
- **Ordre 6F->76** : en-tête 18 octets en 150 (`[ordre @5][x @6][z @10][cible @14]`, 0x8172c0), 22 en 132 (`x y z @6/@10/@14`,
  cible @18, 0x784c30). La traînée (PathToNetworkData 150 0x8f0be0 / 132 0x761520) a un en-tête d'1 octet (nombre << 1) en 150,
  4 en 132 (nombre à l'octet 2). Avant : z lu dans la cible, cible lue dans la traînée. Enum des ordres inchangé (constantes des appelants
  identiques, 3->5, 2->6, 10->11 pour un familier dans les deux).
- **SynchVersion BA->C6** : 150 a supprimé le f32 d'horloge @5 ; l'entier réseau passe de @9 à @5, la version de @13 à @9.
- **Canal 6 RequestJoinTeam 0x64** : 9 octets tassés en 150, 12 en 132 (u32 @4, @8).
- **Chat (canal 5)** : pas d'opcode (identifiant de l'envoyeur, tous, longueur, texte) : n'est plus renuméroté.
- Paquets 150 sans équivalent 132 : 0x46 (24 octets, événements de conseils « ActiveAttackEnemyChampion »..., renommé 0xF7),
  0xE7 (15 octets, sens non retrouvé, renommé 0xF8), anti-bot 0xDC (= 132 0xED, format différent, ignoré).

## Début de partie : lecteurs relus (19/12)

Relus dans l'exe 150 et comparés aux octets d'une partie sans client (`match --wire150`, contrôle `wirecheck.py`) :
StartSpawn 0x5F (case 0x82408d : octets 5 et 6), SpawnMinion 0x7A (case 0x824c1f : équipe et drapeaux u16 @0x1E, taille de vision
@0x24, nom @0x28, skin @0x68), CreateNeutral 0x60 (case 0x823bb2), WorldSendGameNumber 0x8F (case 0x825cda : chaîne @0x2D),
MoveCameraToPoint 0x24 (case 0x827074 : cible @0x12, durée @0x1E), SpawnLevelProp 0xCD (case 0x824d7a), UpdateLevelProp 0xCE
(case 0x8251ca : nom @5, début @0x45, durée @0x49, net id @0x4D, drapeaux @0x51, commande @0x55), CapturePointEvent 0xCF (case
0x825088 : net id @5, @9, @0xA, commande @0xB), CapturePointValue 0xD0 (case 0x825614 : index @5, net id @6, type @0xA, commande
@0xF). EnterLocalVisibility 0xAB : même lecteur (0x811130) pour héros, sbire et tourelle (tables 0xacd988, 0xace568, 0xac9828).

**RespawnPointCommand** (0xD2, 132 0xDF), commande 0 : les deux clients lisent trois flottants @0xF (132 0x7c51d4 -> 0x8d5af0, 150
0x89c4ab -> 0x967b10), donc 27 octets ; le serveur (code commun au 132) en construit 11. Ce n'est pas un changement 132 -> 150.
Côté 150 le paquet est complété à 27 octets avec une position nulle (pas de source pour la position envoyée par Riot).

## Contrôle contre les replays Riot 150 (20/12)

Trois replays LoLReplay de parties réelles en 1.0.0.150 (exe md5 36cc4235…, 29-30/10/2012 ; fichiers projet `150/replays/`,
décodés par lrf150.py) passés dans `wirecheck.py` après dépaquetage des lots 0xFF (compte u8 ; premier paquet : taille u8 + paquet
entier ; suivants : octet de bits, taille = bits 2-7 (63 = octet de taille), bit 0 = même opcode sinon octet d'opcode, bit 1 =
netid + i8 sinon u32). Le replay en 1.0.0.1501 (autre exe) n'est pas utilisé. ~80 types de paquets conformes. Écarts alignés sur Riot :
- CreateTurret 79, SpawnPet 303 (sans l'octet minimap 132), CreateNeutral 331 (un octet nul après RevealEvent ; BuffSide 100/200 et
  RevealEvent 0x2A/0x42 identiques aux nôtres), ShowHealthBar 7 (type @6 et netid @7 lus seulement avec le bit 1), IncrementPlayerScore 20,
  WorldSendGameNumber 173 (plateforme char[32] @0xD, nom d'invocateur du destinataire char[128] @0x2D ; plateforme laissée vide).
- Visibilité des bâtiments (netid 0xFF…, inhibiteurs, nexus) : EnterVisibility 8 octets, EnterLocalVisibility 7, sans corps d'unité.
- Règles de wirecheck corrigées (le serveur était juste) : PlayAnimation (nom court « Run » = 17 octets), clé de paquet des effets et
  buffs : Riot met toujours la clé du personnage lanceur (jamais 0), y compris EliseSpider/EliseSpiderling pour des fichiers d'Elise ;
  un paquet de personnage retombe sur le paquet nommé par `[Package] FallbackPackage` de sa fiche (0x53f0f4 -> 0x53ed40) : EliseSpider,
  EliseSpiderling -> Elise, Nidalee_Cougar -> Nidalee. OnEventWorld : événements 150 87 et 96 avec 4 octets de paramètres.
- Restent refusés par wirecheck sur les replays, sans effet sur notre serveur : DeathRecap à enregistrements de taille variable
  (événement 0x2A, paramètres de 23 octets ; wirecheck suppose 0x2A octets), quelques noms d'effets absents des listes du client,
  SetItem objet 0 et buffs nommés par numéro d'objet (« 3047 ») dans les images clés spectateur.
- Paquets que Riot envoie et que notre serveur n'envoie jamais (non traités) : 0x03 (création des sbires de voie, 132 Barrack_SpawnUnit ;
  Riot n'utilise pas SpawnMinion 0x7A en partie), 0x69 (création de missile), 0x07, 0x10, 0x1E, 0x2B, 0x42 PlayVOCommand, 0x65, 0x91,
  0x9C UseItemAns, 0xBC, 0xC0, 0xE6, 0xED SetShopEnabled, canal 2 0x73, canal 4 0xC1 (réplication non fiable).

## Reste à confirmer

ENet MTU (996 trouvé à la même place),
le hash de paquet des buffs (0 = paquet par défaut du
client) et le retour à l'attaque par défaut sans le -1 de SetAutocast.

## Dans le serveur : traduction au bord du réseau

Le serveur 150 continue de construire les paquets 132 (numéros, formats, tables de réplication) ; la traduction
se fait dans `src/Amberline/Network/Protocol/Patch150Wire.cs` :

- sortie : `PlaintextPacket.ToWireBytes` passe le paquet par `Patch150Wire.ToClient` avant le chiffrement
  (opcode 132 -> 150, formats changés ci-dessus, réplication réécrite dans les tables 150, 0xF4 converti en
  réplication). Un paquet sans équivalent 150 n'est pas envoyé.
- entrée : juste après le déchiffrement (`MatchRuntimeNetwork`, `DuelSession`), `Patch150Wire.FromClient` remet
  le paquet du client au numéro et au format 132. `DuelSession.ClientWire150` l'active ; `MatchRuntimeNetwork` le met à
  vrai, les tests et les outils sans réseau (HeadlessMatch) envoient des paquets 132 et le laissent à faux.
- la classe de chaque unité (héros, sbire, tourelle) est notée à partir des paquets de création, une table par
  partie (`Patch150Units`), pour choisir la table de réplication.

Les tests, les journaux et les décodeurs de diagnostic restent donc en numérotation 132. Contrôles :
`tests/Amberline.Tests/Network/Patch150WireChecks.cs` (`protocol.150-*`).

## Mise à jour de charge (0xE3, Varus Q)

Paquet C2S nouveau en 150, sans équivalent 132 : 0xE3 (un après 0xE2, dernier opcode de l'énumération commune), 18 octets,
envoyé par l'enveloppe de jeu (0x8c24b0) depuis trois fonctions de l'exe : 0x9c0f70 (position de visée, bit 7 à 0),
0x837300 (contrôle de charge de l'interface, bit 7 toujours à 1) et 0x910e00 (bit 7 selon son argument).
Format : `[0] opcode, [1..5] net id (0 : le héros de l'envoyeur), [5] bits 0-5 emplacement, bit 6 livre d'invocateur,
bit 7 relâche, [6..18] x, y, z`. Lire le bit 7 comme la relâche est une déduction (quelle fonction le met), pas une
observation en jeu.

Côté serveur : `Patch150Wire.FromClient` le renomme 0xF6 (numéro propre au serveur, `ChargePackets`), `DuelSession`
l'accepte (net id 0 = héros), `ProductionGameplayDispatcher` le passe à `SpellSystem.UpdateCharge`, qui écrit
`CharVars.ChargePosition`, `ChargeSlot` et `ChargeReleased` pour les scripts. Contrôle :
`scripting.authored150-varus-q-charges-and-fires-on-the-150-release-packet`.

Complément (19/12, matin, corrigé) : l'envoi avec le bit 7 est la fonction 0x8372d0, appelée par 0x837d50. Elle n'envoie
que si l'emplacement est celui qui charge (`cmp ebx, [edi+0x3c]`), puis termine l'état de charge de l'interface. L'état
de charge est une structure globale à 0x2f2eebc ([+5] charge active, [+6] touche tenue, [+8] début). La mise à jour de
chaque image (0x837e20) envoie la visée (0x837cc0 -> 0x9c0f70) tant que [+6] est vrai ; dès que [+6] passe à 0, elle
appelle 0x837d50 et le tir part. Le relâchement de la touche (0x838740, argument vrai) met [+6] à 0. Le bit 7 est donc
envoyé quand le joueur lâche la touche. Non déterminé : si la pression de départ envoie aussi une demande de sort 0xA3
(le serveur en a besoin pour commencer la charge). À vérifier en jeu.

## Commandes de débogage du client (21/12)

Trois commandes de chat pilotent des fonctions déjà présentes dans le client 150. Il faut les triches (`CanCheat`) ; les paquets ne
partent que vers la connexion de l'auteur. Lu dans l'exe, pas encore vu en jeu par ces commandes. Contrôle : `server.cheat-debug-commands`.

| Commande | Paquet 150 | Effet côté client |
|---|---|---|
| `/fog` | 0x7C, 5 octets (0x826028) | inverse le drapeau 0xe71f0c (1 = pas de brouillard) |
| `/fog on`, `/fog off` | 0xA8, 6 octets (0x82603e) | bit 0 de l'octet 5 : 1 = brouillard affiché |
| `/clientspeed [0.1-10]` | 0x12, 9 octets (0x826334 -> 0x79aa30), puis 0xBE | vitesse de l'horloge du client, « Freq » à l'écran ; sans valeur : 1 ; 0 est refusé (horloge arrêtée) |
| `/deterministic confirm` | 0x59, 6 octets, bit 1 de l'octet 5 (0x8245bb -> 0x7f5a10) | horloge comptée en images (0,0333433 s) ; fin seulement à la fermeture du client |

`/fog off` ne change que le dessin : le serveur n'envoie toujours pas les unités que l'équipe ne voit pas. 0x59 rejoue aussi la séquence de
départ du client. La grille de déplacement (drapeau 0xe71f04) et l'horloge de simulation (0xe71eae) n'ont pas de paquet.
