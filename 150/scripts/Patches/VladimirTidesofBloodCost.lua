-- NOT RETAIL. Tides of Blood: Empowered (1.0.0.132 script). The 1.0.0.150 tooltip: "Each stack increases Vladimir's healing and regeneration by @f1@%"; the 132
-- script never fills it. Riot's servers sent 4 / 5 / 6 / 7 / 8, the percent of the spell's rank (0x7D, four 1.0.0.151 replays;
-- VladimirTidesofBlood Effect4 in the 1.0.0.150 data). The regeneration takes the same percent in place of the flat 0.08 of 132, as the healing does
-- since V1.0.0.134 (VladimirTidesofBloodNuke.lua).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "TidesLevel", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel } },
    { Function = BBGetSpellEffect, Params = { DestVar = "TidesPercent", Effect = 4, SpellName = "VladimirTidesofBlood", LevelVar = "TidesLevel" } },
    { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "TidesPercent", Index = 1 } },
    { Function = BBMath, Params = { Src1Var = "TidesPercent", Src1Value = 0, Src2Value = 0.01, DestVar = "TidesFraction", DestVarTable = "InstanceVars", MathOp = MO_MULTIPLY } },
  } },
  { Global = "BuffOnUpdateStatsBuildingBlocks", Function = "BBIncStat", Where = { Stat = "IncPercentHPRegenMod" },
    Set = { Delta = 0, DeltaVar = "TidesFraction", DeltaVarTable = "InstanceVars" } },
}
