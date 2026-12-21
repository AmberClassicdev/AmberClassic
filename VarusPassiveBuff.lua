-- Varus, Living Vengeance (passive), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- On Varus for the whole game. A kill gives him attack speed: 20 % for 3 s (VarusPassiveBuffDisplayMinion); a champion kill or assist
-- 40 % for 6 s instead (VarusPassiveBuffDisplay).
-- Sources: the 1.0.0.150 tooltip (6 s for a champion, 3 s for a minion; its percentages are computed, @f1@ @f2@); guides of May and
-- September 2012 quoting the tooltip (40 % and 20 %). The release's data for these buffs is a copy of another spell's.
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
-- Living Vengeance's tooltip: @f1@ the attack speed after a minion kill (20), @f2@ after a champion kill or assist (40); Riot's 1.0.0.150/151
-- replays send (20, 40) on Varus's passive buff, and the wiki of 25/10/2012 gives the same percentages.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBSetBuffToolTipVar, Params = { Value = 20, Index = 1 } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 40, Index = 2 } },
}
