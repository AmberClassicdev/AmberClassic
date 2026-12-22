-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Burst of Speed: Effect1 (60/75/90/105/120)% attack speed for Effect2 (3) s. While it lasts, every attack or Lunge that lands adds
-- a FioraFlurryDummy stack: Effect3 (7/9/11/13/15)% movement speed each, Effect4 (3) s, up to Effect5 (3) stacks.
SelfExecuteBuildingBlocks = {
  -- Burst of Speed resets the attack timer: Riot's 1.0.0.151 servers followed 38 of 82 casts, within 0.3 s, with an attack packet earlier
  -- than the next one was due (replays with Fiora), as Rengar's Savagery (RengarQ.lua).
  { Function = BBCancelAutoAttack, Params = { TargetVar = "Owner", Reset = true } },
  { Function = BBGetSpellEffect, Params = { DestVar = "AttackSpeed", Effect = 1 } },
  { Function = BBMath, Params = { Src1Var = "AttackSpeed", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVarTable = "NextBuffVars", DestVar = "AttackSpeed" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Duration", Effect = 2 } },
  -- Riot typed it BUFF_CombatEnchancer, not BUFF_Haste (1.0.0.151 replays, every add).
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraFlurry", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 0, DurationVar = "Duration", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "AttackSpeed", RequiredVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "AttackSpeed", DeltaVarTable = "InstanceVars" } },
}
