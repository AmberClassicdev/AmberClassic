-- NOT RETAIL. Overlord's Bloodmail (1.0.0.150). UNIQUE Passive: on a champion kill or assist, restore 200 Health over 5 seconds.
-- Numbers: the item's description in the 1.0.0.150 client text. The heal is the release's own buff Bloodmail2 (Spells/Bloodmail2.lua); one buff, so two copies do not heal twice.
-- Riot's replays (151, the item unchanged since 150; 1 kill, 3 assists): on a kill the buff is the holder's own, type 13 (Heal); on an assist it
-- is cast by the unit that took the kill (the hook's Attacker), type 2 (CombatEnchancer).
ItemOnKillBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "Bloodmail2", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Heal, MaxStack = 1, NumberOfStacks = 1, Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  } },
}
ItemOnAssistBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Attacker", BuffName = "Bloodmail2", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  } },
}
