-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Blood Rush: Effect2 (40/45/50/55/60)% movement speed that falls to nothing over Effect3 (1.5) s, and Effect4 (20/25/30/35/40)% attack
-- speed for Effect5 (3) s (DravenFuryBuff); the numbers agree with the release guide. Reconstruction: the fall is linear; Effect1
-- (4-8) and Coefficient (1) are not used.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "MoveSpeed", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Duration", RequiredVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetBuffRemainingDuration, Params = { TargetVar = "Owner", BuffName = "DravenFury", DestVar = "Remaining" } },
  { Function = BBMath, Params = { Src1Var = "Remaining", Src1Value = 0, Src2Var = "Duration", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_DIVIDE, DestVar = "Fraction" } },
  { Function = BBMath, Params = { Src1Var = "Fraction", Src1Value = 0, Src2Value = 1, MathOp = MO_MIN, DestVar = "Fraction" } },
  { Function = BBMath, Params = { Src1Var = "MoveSpeed", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Var = "Fraction", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Speed" } },
  { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Speed" } },
}
-- Riot's 1.0.0.151 server played Spell2 on Draven at each cast (268 of 268, flags 0x80: no blending, no loop; Draven unchanged in 151).
SelfExecuteBuildingBlocks = {
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell2", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  { Function = BBGetSpellEffect, Params = { DestVar = "MS", Effect = 2 } },
  { Function = BBMath, Params = { Src1Var = "MS", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVarTable = "NextBuffVars", DestVar = "MoveSpeed" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "NextBuffVars", DestVar = "Duration", Effect = 3 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenFury", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Haste, Duration = 0, DurationVar = "Duration", DurationVarTable = "NextBuffVars", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "AS", Effect = 4 } },
  { Function = BBMath, Params = { Src1Var = "AS", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVarTable = "NextBuffVars", DestVar = "AttackSpeed" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "ASDuration", Effect = 5 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenFuryBuff", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 0, DurationVar = "ASDuration", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
