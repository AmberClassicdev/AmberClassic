-- NOT RETAIL. Overlord's Bloodmail (1.0.0.150). UNIQUE Passive: on a champion kill or assist, restore 200 Health over 5 seconds.
-- Numbers: the item description of patch 1.0.0.150 (wiki item page of that patch). The heal is the release's own buff Bloodmail2 (Spells/Bloodmail2.lua); one buff, so two copies do not heal twice.
ItemOnKillBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "Bloodmail2", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Heal, MaxStack = 1, NumberOfStacks = 1, Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  } },
}
ItemOnAssistBuildingBlocks = ItemOnKillBuildingBlocks
