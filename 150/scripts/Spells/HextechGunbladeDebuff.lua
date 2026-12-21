-- Hextech Gunblade: the slow of its active (item 3146). NOT RETAIL: written for Amberline. The 1.0.0.150 stub holds the icon and preloads
-- global_slow.troy; the hooks are those of the 1.0.0.132 HextechGunblade buff side (HextechGunbladeSpell.luaobj). Added with MoveSpeedMod.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "MoveSpeedMod", RequiredVarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", TargetObjectVar = "Owner", EffectName = "Global_Slow.troy", Flags = 0,
      EffectIDVar = "slow", EffectIDVarTable = "InstanceVars", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "slow", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "MoveSpeedMod",
      DeltaVarTable = "InstanceVars" } },
}
