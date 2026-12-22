-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Riposte's passive: Effect1 (15/20/25/30/35) attack damage once Riposte has a rank.
PersistsThroughDeath = true
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "Level" } },
  { Function = BBIf, Params = { Src1Var = "Level", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Bonus", Effect = 1, SpellName = "FioraRiposte", LevelVar = "Level" } },
    { Function = BBIncStat, Params = { Stat = IncFlatPhysicalDamageMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Bonus" } },
  } },
}
