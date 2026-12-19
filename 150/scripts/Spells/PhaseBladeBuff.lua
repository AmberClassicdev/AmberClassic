-- NOT RETAIL. Maw of Malmortius's Attack Damage (1.0.0.150): +1 for every whole 2.5% of maximum Health missing. Numbers: the item description of patch 1.0.0.150 (wiki item page of that patch).
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetPAROrHealth, Params = { DestVar = "Health", OwnerVar = "Owner", Function = GetHealth, PARType = PAR_MANA } },
  { Function = BBGetPAROrHealth, Params = { DestVar = "MaxHealth", OwnerVar = "Owner", Function = GetMaxHealth, PARType = PAR_MANA } },
  { Function = BBMath, Params = { Src1Var = "Health", Src2Var = "MaxHealth", Src1Value = 0, Src2Value = 0, DestVar = "Fraction", MathOp = MO_DIVIDE } },
  { Function = BBMath, Params = { Src1Value = 1, Src2Var = "Fraction", Src2Value = 0, DestVar = "Missing", MathOp = MO_SUBTRACT } },
  { Function = BBMath, Params = { Src1Var = "Missing", Src1Value = 0, Src2Value = 0.025, DestVar = "Steps", MathOp = MO_DIVIDE } },
  { Function = BBMath, Params = { Src1Var = "Steps", Src1Value = 0, Src2Value = 0, DestVar = "Bonus", MathOp = MO_ROUNDDOWN } },
  { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Value = 0, DestVar = "Bonus", MathOp = MO_MAX } },
  { Function = BBIncStat, Params = { Stat = IncFlatPhysicalDamageMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Bonus" } },
}
