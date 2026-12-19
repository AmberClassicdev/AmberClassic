-- Syndra, Force of Will: the slow of the throw (see SyndraWCast.lua). NOT RETAIL: written for Amberline, after the shipped Slow buff.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "MoveSpeedMod", RequiredVarTable = "InstanceVars" } },
  { Function = BBApplyAssistMarker, Params = { Duration = 10, TargetVar = "Owner", SourceVar = "Attacker" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", DeltaVar = "MoveSpeedMod",
      DeltaVarTable = "InstanceVars", Delta = 0 } },
}
