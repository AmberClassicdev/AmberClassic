-- NOT RETAIL. Sadism (1.0.0.132 script), skin 6, Rageborn Mundo: Riot's server replaced his Run by Run2 while the buff lasted (one 1.0.0.152
-- replay with the skin: 15 of 15; nine replays with other skins never did). drmundo_orc_run2.anm and the clip are in the 1.0.0.150 client,
-- and the 151 and 152 notes do not name Dr. Mundo.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "MundoSkin" } },
    { Function = BBIf, Params = { Src1Var = "MundoSkin", Value2 = 6, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Run2", OwnerVar = "Owner" } },
    } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "MundoSkin" } },
    { Function = BBIf, Params = { Src1Var = "MundoSkin", Value2 = 6, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Run", OwnerVar = "Owner" } },
    } },
  } },
}
