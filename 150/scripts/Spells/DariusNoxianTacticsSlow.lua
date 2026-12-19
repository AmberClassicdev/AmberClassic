-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Crippling Strike's slow: InstanceVars.MoveSpeedMod (negative) on movement speed (multiplicative, as Hamstring) and attack speed.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "MoveSpeedMod", RequiredVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "MoveSpeedMod", DeltaVarTable = "InstanceVars" } },
  { Function = BBIncStat, Params = { Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "MoveSpeedMod", DeltaVarTable = "InstanceVars" } },
}
