-- NOT RETAIL. GarenPassive, 1.0.0.150: the passive's buff on Garen (added by GarenRecouperateOn.lua). Its 150 tooltip shows "Bonus Health
-- Regen per 5 seconds: @f1@" and the delay "@f2@ seconds": 0.5% of maximum health x 5, and 9 (values and the 10 s
-- refresh of Riot's 1.0.0.151 replays: 14/15/17 ..., 9; whole numbers).
BuffOnUpdateActionsBuildingBlocks = {
  {Function = BBExecutePeriodically, Params = {TimeBetweenExecutions = 10, TrackTimeVar = "LastTip", TrackTimeVarTable = "InstanceVars",
    ExecuteImmediately = true}, SubBlocks = {
    {Function = BBGetPAROrHealth, Params = {DestVar = "MaxHealth", OwnerVar = "Owner", Function = GetMaxHealth, PARType = PAR_MANA}},
    {Function = BBMath, Params = {Src1Var = "MaxHealth", Src1Value = 0, Src2Value = 0.025, DestVar = "PerFive", MathOp = MO_MULTIPLY}},
    {Function = BBMath, Params = {Src1Var = "PerFive", Src1Value = 0, Src2Value = 0, DestVar = "PerFive", MathOp = MO_ROUND}},
    {Function = BBSetBuffToolTipVar, Params = {Value = 0, ValueVar = "PerFive", Index = 1}},
    {Function = BBSetBuffToolTipVar, Params = {Value = 9, Index = 2}},
  }},
}
