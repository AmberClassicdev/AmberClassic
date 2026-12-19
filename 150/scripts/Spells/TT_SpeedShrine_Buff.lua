-- NOT RETAIL. The new Twisted Treeline's speed shrine buff (1.0.0.150). Tooltip game_buff_tooltip_TT_SpeedShrine_Buff: "This unit has 20%
-- increased Movement Speed. This bonus fades over time." Reconstruction: it fades evenly to nothing over its 10 seconds, the Crystal
-- Scar speed shrine's duration (LoL wiki, page Speed Shrine, revision of 3 November 2012: duration 0:10); no 2012 source gives the
-- Twisted Treeline's.
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "SpeedMod", DestVarTable = "InstanceVars", SrcValue = 0.2 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.5, TrackTimeVar = "LastFade", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = false }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "SpeedMod", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0.01, DestVar = "SpeedMod", DestVarTable = "InstanceVars", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "SpeedMod", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0, DestVar = "SpeedMod", DestVarTable = "InstanceVars", MathOp = MO_MAX } },
  } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", DeltaVar = "SpeedMod", DeltaVarTable = "InstanceVars", Delta = 0 } },
}
