-- NOT RETAIL. Hyper Charge, 1.0.0.150 (Jayce released in 1.0.0.140). The globals are the 150 file's. Jayce's next Effect1 attacks have the
-- highest attack speed (here +500% attack speed, which reaches the cap) and deal Effect4 percent of their damage (150 tooltip). The buff
-- lasts 3.6 s at most, the RiotZed public source's length (no 150 source gives one). The shots play as plain cannon shots, not
-- as JayceHyperChargeRangedAttack (CharScriptJayce.lua says why).
SelfExecuteBuildingBlocks = {
  {Function = BBGetSpellEffect, Params = {DestVar = "Left", DestVarTable = "NextBuffVars", Effect = 1}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Percent", Effect = 4}},
  {Function = BBMath, Params = {Src1Var = "Percent", Src1Value = 0, Src2Value = 100, DestVar = "Scale", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceHyperCharge", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3.6, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
}
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "Left", RequiredVarTable = "InstanceVars"}},
  {Function = BBRequireVar, Params = {RequiredVar = "Scale", RequiredVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBIncStat, Params = {Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", Delta = 5}},
}
BuffOnHitUnitBuildingBlocks = {
  {Function = BBMath, Params = {Src1Var = "DamageAmount", Src2Var = "Scale", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
    DestVar = "DamageAmount", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "Left", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, DestVar = "Left",
    DestVarTable = "InstanceVars", MathOp = MO_SUBTRACT}},
  {Function = BBIf, Params = {Src1Var = "Left", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_LESS_THAN_OR_EQUAL}, SubBlocks = {
    {Function = BBSpellBuffRemoveCurrent, Params = {TargetVar = "Owner"}},
  }},
}
