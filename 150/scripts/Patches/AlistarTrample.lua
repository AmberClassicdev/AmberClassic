-- NOT RETAIL. Trample's effects (1.0.0.132 script). The 132 script keeps its six effects in one variable, so only the last one is removed when the
-- buff ends. Riot's 1.0.0.150/151 server removed all six with it (278 of 310 casts, 3.1 to 3.3 s; the rest end with the recording or out of
-- sight): each has its own variable here.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "alistar_trample_01.troy" }, Set = { EffectIDVar = "TrampleGround" } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "alistar_nose_puffs.troy", BoneName = "BUFFBONE_CSTM_NOSE1" }, Set = { EffectIDVar = "TrampleNose1" } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "alistar_trample_head.troy" }, Set = { EffectIDVar = "TrampleHead" } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "alistar_nose_puffs.troy", BoneName = "BUFFBONE_CSTM_NOSE2" }, Set = { EffectIDVar = "TrampleNose2" } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "alistar_trample_hand.troy", BoneName = "L_hand" }, Set = { EffectIDVar = "TrampleLeftHand" } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "alistar_trample_hand.troy", BoneName = "R_hand" }, Set = { EffectIDVar = "TrampleRightHand" } },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectRemove", Where = { EffectIDVar = "TremorsFx" }, Blocks = {
    { Function = "Matched", Set = { EffectIDVar = "TrampleRightHand" } },
    { Function = "Matched", Set = { EffectIDVar = "TrampleLeftHand" } },
    { Function = "Matched", Set = { EffectIDVar = "TrampleNose2" } },
    { Function = "Matched", Set = { EffectIDVar = "TrampleHead" } },
    { Function = "Matched", Set = { EffectIDVar = "TrampleNose1" } },
    { Function = "Matched", Set = { EffectIDVar = "TrampleGround" } },
  } },
}
