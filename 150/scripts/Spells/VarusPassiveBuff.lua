-- Varus, Living Vengeance (passive), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- On Varus for the whole game. A kill gives him attack speed: 20 % for 3 s (VarusPassiveBuffDisplayMinion); a champion kill or assist
-- 40 % for 6 s instead (VarusPassiveBuffDisplay).
-- Sources: the 1.0.0.150 tooltip (6 s for a champion, 3 s for a minion; its percentages are computed, @f1@ @f2@); the wiki's patch
-- history (6 s until V6.24). Reconstruction: 20 % and 40 % (release guides); the release's data for these buffs is a copy of another spell's.
BuffOnKillBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Speed", DestVarTable = "NextBuffVars", SrcValue = 0.4 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "VarusPassiveBuffDisplay", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 6, BuffVarsTable = "NextBuffVars", TickRate = 0,
        CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_HERO }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Speed", DestVarTable = "NextBuffVars", SrcValue = 0.2 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "VarusPassiveBuffDisplayMinion", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars", TickRate = 0,
        CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
BuffOnAssistBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Speed", DestVarTable = "NextBuffVars", SrcValue = 0.4 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "VarusPassiveBuffDisplay", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 6, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
}
