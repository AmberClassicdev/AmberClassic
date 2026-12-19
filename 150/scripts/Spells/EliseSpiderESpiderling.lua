-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- A spiderling in the air with Elise (see EliseSpiderEInitial): untargetable, unable to move or attack until she lands, then it comes
-- down at a random point 100 to 200 from her (a judgement: the 4.17 kit puts them 200 away on a ring).
OnBuffActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Elise", BuffName = "EliseSpiderE" }, SubBlocks = {
    
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
  { Function = BBIf, Params = { Src1Var = "Elise", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBGetRandomPointInAreaUnit, Params = { TargetVar = "Elise", Radius = 200, InnerRadius = 100, ResultVar = "PetPos" } },
    { Function = BBTeleportToPosition, Params = { OwnerVar = "Owner", CastPositionName = "PetPos" } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spiderling_E_land.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
}
