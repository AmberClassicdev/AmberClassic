-- Lulu, Whimsy on an ally (see LuluW.lua). NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Speed", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Power", RequiredVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", DeltaVar = "Speed", DeltaVarTable = "InstanceVars",
      Delta = 0 } },
  { Function = BBIncStat, Params = { Stat = IncFlatMagicDamageMod, TargetVar = "Owner", DeltaVar = "Power", DeltaVarTable = "InstanceVars",
      Delta = 0 } },
}
