-- Ziggs, Satchel Charge: the recast that detonates the lying charge (see ZiggsW.lua). NOT RETAIL: written for Amberline.
-- Pool Party Ziggs (skin 3) gets ZiggsW_manualquack_pool at the charge when he sets it off by hand: the 150 ZiggsWToggle stub preloads it
-- and no other skin has a counterpart. Reconstruction: where it plays (the charge's point, CharVars.ZiggsWPosition from ZiggsW.lua).
SelfExecuteBuildingBlocks = {
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ZiggsSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZiggsSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Position", SrcVar = "ZiggsWPosition", SrcVarTable = "CharVars" } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Position", EffectName = "ZiggsW_manualquack_pool.troy", Flags = 0,
        EffectIDVar = "Quack", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
        SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZiggsW" } },
}
