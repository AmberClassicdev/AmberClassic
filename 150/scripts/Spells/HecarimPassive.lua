-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Warpath (see CharScriptHecarim): attack damage from bonus movement speed.
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "Speed" } },
  { Function = BBMath, Params = { Src1Var = "Speed", Src1Value = 0, Src2Var = "BaseSpeed", Src2VarTable = "CharVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Bonus" } },
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "OwnerLevel" } },
  { Function = BBMath, Params = { Src1Var = "OwnerLevel", Src1Value = 0, Src2Value = 3, MathOp = MO_DIVIDE, DestVar = "Steps" } },
  { Function = BBMath, Params = { Src1Var = "Steps", Src1Value = 0, Src2Value = 0, MathOp = MO_ROUNDDOWN, DestVar = "Steps" } },
  { Function = BBMath, Params = { Src1Var = "Steps", Src1Value = 0, Src2Value = 5, MathOp = MO_MIN, DestVar = "Steps" } },
  { Function = BBMath, Params = { Src1Var = "Steps", Src1Value = 0, Src2Value = 0.025, MathOp = MO_MULTIPLY, DestVar = "Ratio" } },
  { Function = BBMath, Params = { Src1Var = "Ratio", Src1Value = 0, Src2Value = 0.1, MathOp = MO_ADD, DestVar = "Ratio" } },
  { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "AttackDamage" } },
  { Function = BBIncStat, Params = { Stat = IncFlatPhysicalDamageMod, TargetVar = "Owner", Delta = 0, DeltaVar = "AttackDamage" } },
}
