-- NOT RETAIL. VladimirTidesofBloodNuke (1.0.0.132 script: the Tides of Blood buff that raises Vladimir's healing) with the 1.0.0.134 change "Tides
-- of Blood healing bonus adjusted to 4 / 5 / 6 / 7 / 8% per rank from 8% at all levels" (patch notes 1.0.0.134; Vladimir's patch history on the
-- League of Legends wiki). The script multiplies the stack count by 0.08; this patch reads the percent of the rank from the player's 150 spell
-- data (VladimirTidesofBlood Effect4, 4 / 5 / 6 / 7 / 8, the number the 150 tooltip shows) and uses it instead.
Patches = {
  { Global = "BuffOnHealBuildingBlocks", Function = "BBMath", Where = { Src1Var = "Count", Src2Value = 0.08, DestVar = "bonusHealPercent" },
    Before = {
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "TidesLevel", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel } },
      { Function = BBGetSpellEffect, Params = { DestVar = "TidesPercent", Effect = 4, SpellName = "VladimirTidesofBlood", LevelVar = "TidesLevel" } },
      { Function = BBMath, Params = { Src1Var = "TidesPercent", Src1Value = 0, Src2Value = 0.01, DestVar = "TidesFraction", MathOp = MO_MULTIPLY } },
    },
    Set = { Src2Var = "TidesFraction" } },
}
