-- NOT RETAIL. Potion_Internal, the restoring buff of the Health and Mana Potions (1.0.0.132 script: 10 health and 5 mana once a second).
-- Riot's 1.0.0.150/151 replays: the potions are regeneration. On the drink the hero's replicated health regeneration rises by 10 a second
-- (64 potions read) or its mana regeneration by 6.667 a second (5 read), and the pools follow at the regeneration's own steps. So the
-- totals are the client text's: 150 health and 100 mana over 15 seconds.
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBIncHealth", Block = { Function = BBSetVarInTable, Params = { DestVar = "Unused", SrcValue = 0 } } },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBIncPAR", Block = { Function = BBSetVarInTable, Params = { DestVar = "Unused", SrcValue = 0 } } },
  { Global = "BuffOnUpdateStatsBuildingBlocks", Append = {
    { Function = BBGetBuffCountFromAll, Params = { DestVar = "HealthPotions", TargetVar = "Owner", BuffName = "RegenerationPotion" } },
    { Function = BBIf, Params = { Src1Var = "HealthPotions", Value2 = 1, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIncStat, Params = { Stat = IncFlatHPRegenMod, TargetVar = "Owner", Delta = 10 } },
    } },
    { Function = BBGetBuffCountFromAll, Params = { DestVar = "ManaPotions", TargetVar = "Owner", BuffName = "FlaskOfCrystalWater" } },
    { Function = BBIf, Params = { Src1Var = "ManaPotions", Value2 = 1, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIncFlatPARRegenMod, Params = { PARType = PAR_MANA, TargetVar = "Owner", Delta = 6.6666667 } },
    } },
  } },
}
