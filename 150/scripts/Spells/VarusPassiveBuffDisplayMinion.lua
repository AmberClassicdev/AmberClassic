-- Varus, Living Vengeance: the attack speed after a kill (see VarusPassiveBuff.lua). NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Speed", RequiredVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", DeltaVar = "Speed", DeltaVarTable = "InstanceVars", Delta = 0 } },
}
