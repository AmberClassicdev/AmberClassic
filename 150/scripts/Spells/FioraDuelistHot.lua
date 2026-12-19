-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Duelist's regeneration: 7 + level health over 6 s for each stack (each stack runs this script).
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "OwnerLevel" } },
  { Function = BBMath, Params = { Src1Var = "OwnerLevel", Src1Value = 0, Src2Value = 7, MathOp = MO_ADD, DestVar = "PerStack" } },
  { Function = BBMath, Params = { Src1Var = "PerStack", Src1Value = 0, Src2Value = 6, MathOp = MO_DIVIDE, DestVar = "PerSecond" } },
  { Function = BBIncStat, Params = { Stat = IncFlatHPRegenMod, TargetVar = "Owner", Delta = 0, DeltaVar = "PerSecond" } },
}
