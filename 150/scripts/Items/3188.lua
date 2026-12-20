-- NOT RETAIL. Blackfire Torch (1.0.0.150). UNIQUE Passive: spells burn the target champion for 5% of its current Health as magic damage
-- over 3 seconds, half for area spells and spells that deal damage over time. Numbers: the item's description in the 1.0.0.150 client text;
-- the halving for damage over time: the item's page on the League of Legends wiki, revision of 4 November 2012 (1.0.0.150 was live). A spell's
-- damage over time is its DAMAGESOURCE_SPELLPERSIST hits here; DAMAGESOURCE_PERIODIC (buff ticks, this burn's own) starts no burn, which
-- is a choice: the wiki does not say. The burn is the release's buff KitaesAphoticOrb2 (Spells/KitaesAphoticOrb2.lua); a new hit
-- replaces it with the new amount. The burn's own ticks are periodic damage and start no new burn.
-- Duration 3.5 (was 3.25): the ticks come on the target's pass (first pass after the add, then the first pass a second after the last,
-- 1.07 s here, 1.03 to 1.05 s at Riot), so the third one lands up to 3.47 s after the add; the buff's own TicksLeft keeps it at three.
ItemOnDealDamageBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Share", SrcValue = 0 } },
    { Function = BBIf, Params = { CompareOp = CO_DAMAGE_SOURCETYPE_IS, Value2 = DAMAGESOURCE_SPELL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Share", SrcValue = 0.05 } },
    } },
    { Function = BBElseIf, Params = { CompareOp = CO_DAMAGE_SOURCETYPE_IS, Value2 = DAMAGESOURCE_SPELLAOE }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Share", SrcValue = 0.025 } },
    } },
    { Function = BBElseIf, Params = { CompareOp = CO_DAMAGE_SOURCETYPE_IS, Value2 = DAMAGESOURCE_SPELLPERSIST }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Share", SrcValue = 0.025 } },
    } },
    { Function = BBIf, Params = { Src1Var = "Share", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBGetPAROrHealth, Params = { DestVar = "Health", OwnerVar = "Target", Function = GetHealth, PARType = PAR_MANA } },
      { Function = BBMath, Params = { Src1Var = "Health", Src2Var = "Share", Src1Value = 0, Src2Value = 0, DestVar = "Total", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "Total", Src1Value = 0, Src2Value = 3, DestVar = "Tick", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "KitaesAphoticOrb2", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Damage, MaxStack = 1, NumberOfStacks = 1, Duration = 3.5, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    } },
  } },
}
