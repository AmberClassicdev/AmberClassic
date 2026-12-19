-- Rengar, Battle Roar: armor and magic resist (see RengarW.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The 1.0.0.150 stub of this name carries the icon and the name RengarWBuff and preloads RengarWArmorMR and RengarWArmorMR_Max.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Resist", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Max", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBIf, Params = { Src1Var = "Max", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "RengarWArmorMR_Max.troy", Flags = 0, EffectIDVar = "Fx",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
        SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "RengarWArmorMR.troy", Flags = 0, EffectIDVar = "Fx",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
        SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncFlatArmorMod, TargetVar = "Owner", DeltaVar = "Resist", DeltaVarTable = "InstanceVars", Delta = 0 } },
  { Function = BBIncStat, Params = { Stat = IncFlatSpellBlockMod, TargetVar = "Owner", DeltaVar = "Resist", DeltaVarTable = "InstanceVars", Delta = 0 } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Fx", EffectIDVarTable = "InstanceVars" } },
}
