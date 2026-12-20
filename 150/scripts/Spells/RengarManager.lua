-- Rengar: the glow of full Ferocity. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Hidden, on Rengar for the whole game (CharScriptRengar.lua; the 1.0.0.150 character script preloads RengarManager, whose stub preloads
-- RengarPassiveMax.troy: Rengar_Passive_Knife_Ready, Zap emitters and the RengarManager buffactivate sound). While Ferocity is at five the
-- effect shows, and it goes when the empowered ability spends it.
-- Choice from Riot's 4.17 server (RiotZed kit.rengar.ferocity-traffic: its successor effect on BUFFBONE_GLB_WEAPON_1 and on L_Hand, created
-- when Ferocity reached five and killed in the frame of the empowered cast): the same two bones, the 150 skeleton has both.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetPAROrHealth, Params = { DestVar = "Ferocity", OwnerVar = "Owner", Function = GetPAR, PARType = PAR_OTHER } },
  { Function = BBSetVarInTable, Params = { DestVar = "Full", SrcValue = 0 } },
  { Function = BBIf, Params = { Src1Var = "Ferocity", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Full", SrcValue = 1 } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Full", Src2Var = "Shown", Src2VarTable = "InstanceVars", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Shown", DestVarTable = "InstanceVars", SrcVar = "Full" } },
    { Function = BBIf, Params = { Src1Var = "Full", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "RengarPassiveMax.troy", BoneName = "Buffbone_Glb_Weapon_1",
          Flags = 0, EffectIDVar = "Weapon", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing",
          SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
          SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "RengarPassiveMax.troy", BoneName = "L_Hand",
          Flags = 0, EffectIDVar = "Hand", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing",
          SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
          SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Weapon", EffectIDVarTable = "InstanceVars" } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Hand", EffectIDVarTable = "InstanceVars" } },
    } },
  } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Shown", DestVarTable = "InstanceVars", SrcValue = 0 } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Weapon", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Hand", EffectIDVarTable = "InstanceVars" } },
}
