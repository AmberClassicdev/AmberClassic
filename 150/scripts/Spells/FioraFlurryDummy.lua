-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Burst of Speed's movement speed: FioraFlurry's Effect3 % for each stack (each stack runs this script).
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "PerStack", Effect = 3, SpellName = "FioraFlurry", LevelVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "PerStack", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "Speed" } },
  { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Speed" } },
}
