-- Lulu, Wild Growth: the slow near the grown ally (see LuluR.lua). NOT RETAIL: written for Amberline, after the shipped Slow buff.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Slow", RequiredVarTable = "InstanceVars" } },
  { Function = BBApplyAssistMarker, Params = { Duration = 10, TargetVar = "Owner", SourceVar = "Attacker" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", DeltaVar = "Slow",
      DeltaVarTable = "InstanceVars", Delta = 0 } },
}
