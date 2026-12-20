-- NOT RETAIL. Agony's Embrace (1.0.0.150): the wait before the shield. EvelynnR.lua adds it on Evelynn for 0.5 s with InstanceVars.Shield; when it
-- ends she gains EvelynnRShield for 6 s. Riot's 1.0.0.151 traffic adds the shield 0.38 to 0.62 s after the hit (mean 0.48, 21 casts); the 0.5 is
-- a choice from that mean. Internal: Riot never sends such a buff.
OnBuffActivateBuildingBlocks = {
  {Function = BBRequireVar, Params = {RequiredVar = "Shield", RequiredVarTable = "InstanceVars"}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "Shield", DestVarTable = "NextBuffVars", SrcVar = "Shield", SrcVarTable = "InstanceVars"}},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EvelynnRShield", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 6, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  }},
}
