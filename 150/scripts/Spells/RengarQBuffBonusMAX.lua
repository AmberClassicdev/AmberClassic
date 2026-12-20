-- Rengar, Savagery: the doubled attack speed after a Ferocity hit (see RengarQ.lua). NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Speed", RequiredVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", DeltaVar = "Speed", DeltaVarTable = "InstanceVars", Delta = 0 } },
}
