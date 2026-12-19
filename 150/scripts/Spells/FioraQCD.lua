-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Lunge's second-cast window. When it closes (the second lunge or the end of the window), the full cooldown starts.
OnBuffDeactivateBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 0, DestVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Cooldown", Effect = 0, DataField = "Cooldown", DataFieldByLevel = true, SpellName = "FioraQ", LevelVar = "Level" } },
  { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
  { Function = BBMath, Params = { Src1Value = 1, Src2Var = "CooldownStat", Src2Value = 0, MathOp = MO_ADD, DestVar = "Multiplier" } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src1Value = 0, Src2Var = "Multiplier", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Cooldown" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 0, Src = 0, BroadcastEvent = false, SrcVar = "Cooldown" } },
}
