-- Rengar, Bola Strike: the slow, fading to nothing over its duration (see RengarE.lua); under the root it does nothing. NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Slow", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Duration", RequiredVarTable = "InstanceVars" } },
  { Function = BBApplyAssistMarker, Params = { Duration = 10, TargetVar = "Owner", SourceVar = "Attacker" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetBuffRemainingDuration, Params = { TargetVar = "Owner", BuffName = "RengarESlow", DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Left", Src2Var = "Duration", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
      DestVar = "Share", MathOp = MO_DIVIDE } },
  { Function = BBMath, Params = { Src1Var = "Share", Src2Var = "Slow", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
      DestVar = "Mod", MathOp = MO_MULTIPLY } },
  { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", DeltaVar = "Mod", Delta = 0 } },
}
