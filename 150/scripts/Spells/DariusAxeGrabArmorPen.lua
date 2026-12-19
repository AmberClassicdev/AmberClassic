-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Apprehend's passive: 5/10/15/20/25% armor penetration (Effect1 of DariusAxeGrabCone), 5% per rank.
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "Level" } },
  { Function = BBIf, Params = { Src1Var = "Level", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Penetration", Effect = 1, SpellName = "DariusAxeGrabCone", LevelVar = "Level" } },
    { Function = BBMath, Params = { Src1Var = "Penetration", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "Penetration" } },
    { Function = BBIncStat, Params = { Stat = IncPercentArmorPenetrationMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Penetration" } },
  } },
}
