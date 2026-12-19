-- NOT RETAIL. Blackfire Torch (1.0.0.150). UNIQUE Passive: spells burn the target champion for 5% of its current Health as magic damage
-- over 3 seconds, half for area spells. Numbers: the item description of patch 1.0.0.150 (wiki item page of that patch). The burn is the release's buff KitaesAphoticOrb2 (Spells/KitaesAphoticOrb2.lua); a new hit
-- replaces it with the new amount. The burn's own ticks are periodic damage and start no new burn.
ItemOnDealDamageBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Share", SrcValue = 0 } },
    { Function = BBIf, Params = { CompareOp = CO_DAMAGE_SOURCETYPE_IS, Value2 = DAMAGESOURCE_SPELL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Share", SrcValue = 0.05 } },
    } },
    { Function = BBElseIf, Params = { CompareOp = CO_DAMAGE_SOURCETYPE_IS, Value2 = DAMAGESOURCE_SPELLAOE }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Share", SrcValue = 0.025 } },
    } },
    { Function = BBIf, Params = { Src1Var = "Share", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBGetPAROrHealth, Params = { DestVar = "Health", OwnerVar = "Target", Function = GetHealth, PARType = PAR_MANA } },
      { Function = BBMath, Params = { Src1Var = "Health", Src2Var = "Share", Src1Value = 0, Src2Value = 0, DestVar = "Total", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "Total", Src1Value = 0, Src2Value = 3, DestVar = "Tick", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "KitaesAphoticOrb2", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Damage, MaxStack = 1, NumberOfStacks = 1, Duration = 3.25, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    } },
  } },
}
