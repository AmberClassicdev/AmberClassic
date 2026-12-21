-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Warpath (see CharScriptHecarim): attack damage from bonus movement speed.
-- The 150 buff tooltip reads "@f2@% of his bonus movement speed" and "Current Attack Damage Bonus: @f1@": the stats hook keeps both in
-- InstanceVars and the actions hook sets them (Riot's 1.0.0.151 traffic, replay 462aa71d1f: 178 entries, 1 = the AD bonus, 2 = the share in percent, 10 at level 1).
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "Speed" } },
  { Function = BBMath, Params = { Src1Var = "Speed", Src1Value = 0, Src2Var = "BaseSpeed", Src2VarTable = "CharVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Bonus" } },
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "OwnerLevel" } },
  { Function = BBMath, Params = { Src1Var = "OwnerLevel", Src1Value = 0, Src2Value = 3, MathOp = MO_DIVIDE, DestVar = "Steps" } },
  { Function = BBMath, Params = { Src1Var = "Steps", Src1Value = 0, Src2Value = 0, MathOp = MO_ROUNDDOWN, DestVar = "Steps" } },
  { Function = BBMath, Params = { Src1Var = "Steps", Src1Value = 0, Src2Value = 0.025, MathOp = MO_MULTIPLY, DestVar = "Ratio" } },
  { Function = BBMath, Params = { Src1Var = "Ratio", Src1Value = 0, Src2Value = 0.1, MathOp = MO_ADD, DestVar = "Ratio" } },
  { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "AttackDamage" } },
  { Function = BBIncStat, Params = { Stat = IncFlatPhysicalDamageMod, TargetVar = "Owner", Delta = 0, DeltaVar = "AttackDamage" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "AttackDamage", SrcVar = "AttackDamage" } },
  { Function = BBMath, Params = { Src1Var = "Ratio", Src1Value = 0, Src2Value = 100, MathOp = MO_MULTIPLY, DestVar = "Percent" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Percent", SrcVar = "Percent" } },
  { Function = BBSetStatus, Params = { Status = SetGhosted, TargetVar = "Owner", SrcValue = true } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "AttackDamage", ValueVarTable = "InstanceVars", Index = 1 } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "Percent", ValueVarTable = "InstanceVars", Index = 2 } },
}
