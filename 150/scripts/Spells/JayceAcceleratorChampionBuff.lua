-- NOT RETAIL. Acceleration Gate's haste (1.0.0.150): InstanceVars.Speed (a fraction), Start (game time) and SpeedTime, set by
-- JayceAccelerationGate. The bonus fades in a straight line to 0 over SpeedTime (150 tooltip: "this bonus fades over the duration").
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "Speed", RequiredVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBGetGameTime, Params = {SecondsVar = "Now"}},
  {Function = BBMath, Params = {Src1Var = "Now", Src2Var = "Start", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0, DestVar = "Elapsed", MathOp = MO_SUBTRACT}},
  {Function = BBMath, Params = {Src1Var = "Elapsed", Src2Var = "SpeedTime", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0, DestVar = "Spent", MathOp = MO_DIVIDE}},
  {Function = BBMath, Params = {Src2Var = "Spent", Src1Value = 1, Src2Value = 0, DestVar = "Left", MathOp = MO_SUBTRACT}},
  {Function = BBIf, Params = {Src1Var = "Left", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBMath, Params = {Src1Var = "Left", Src2Var = "Speed", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0, DestVar = "Bonus", MathOp = MO_MULTIPLY}},
    {Function = BBIncStat, Params = {Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", DeltaVar = "Bonus", Delta = 0}},
  }},
}
