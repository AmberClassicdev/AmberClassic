-- NOT RETAIL. Agony's Embrace's slow (1.0.0.150): InstanceVars.MoveSpeedMod (negative, set by EvelynnR). The 150 file's globals show the
-- slow effect itself.
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "MoveSpeedMod", RequiredVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", DeltaVar = "MoveSpeedMod",
    DeltaVarTable = "InstanceVars", Delta = 0}},
}
