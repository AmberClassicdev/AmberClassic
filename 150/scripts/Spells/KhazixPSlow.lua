-- NOT RETAIL. Unseen Threat's slow (1.0.0.150): InstanceVars.MoveSpeedMod (negative, set by KhazixPassive), applied as the 1.0.0.132
-- Slow buff applies it. No effect: Riot's 1.0.0.150/151 server drew none with any of the 486 KhazixPSlow of the replays.
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "MoveSpeedMod", RequiredVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", DeltaVar = "MoveSpeedMod",
    DeltaVarTable = "InstanceVars", Delta = 0}},
}
