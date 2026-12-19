-- Nautilus, Riptide: the slow, fading to nothing over its 2 s (see NautilusSplashZone.lua). NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "MoveSpeedMod", RequiredVarTable = "InstanceVars" } },
  { Function = BBApplyAssistMarker, Params = { Duration = 10, TargetVar = "Owner", SourceVar = "Attacker" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetBuffRemainingDuration, Params = { TargetVar = "Owner", BuffName = "NautilusSplashZoneSlow", DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Left", Src1Value = 0, Src2Value = 0.5, DestVar = "Fraction", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "MoveSpeedMod", Src1VarTable = "InstanceVars", Src2Var = "Fraction", Src1Value = 0, Src2Value = 0,
      DestVar = "Now", MathOp = MO_MULTIPLY } },
  { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", DeltaVar = "Now", Delta = 0 } },
}
