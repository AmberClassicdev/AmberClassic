-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Whirling Death's recast window (the 150 file's SpellToggleSlot 4 toggles R). It ends when the axes turn (a champion hit, the recast,
-- the end of their range) or after 40 s; then the axes count as turned and R's cooldown starts, minus the time since the cast.
-- It is also the spell in the R slot while the axes fly out: an instant cast (the 150 file's Instacast flag) that turns them.
SelfExecuteBuildingBlocks = {
  { Function = BBTurnLineMissile, Params = { MissileIDVarTable = "CharVars", MissileIDVar = "RMissile", MissileID = 0, Lead = 835 } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenRDoublecast", ResetDuration = 0 } },
}
BuffOnLaunchMissileBuildingBlocks = {
  { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "RMissile", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RMissile", SrcVar = "missileId" } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetSpell, Params = { SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenRCast", TargetVar = "Owner" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RTurned", SrcValue = true } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RHits", SrcValue = 0 } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Cooldown", Effect = 0, DataField = "Cooldown", DataFieldByLevel = true, SpellName = "DravenRCast", LevelVar = "Level" } },
  { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
  { Function = BBMath, Params = { Src1Value = 1, Src2Var = "CooldownStat", Src2Value = 0, MathOp = MO_ADD, DestVar = "Multiplier" } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src1Value = 0, Src2Var = "Multiplier", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Cooldown" } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "RCastTime", Src2VarTable = "CharVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Elapsed" } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src1Value = 0, Src2Var = "Elapsed", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Cooldown" } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Cooldown" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 3, Src = 0, BroadcastEvent = false, SrcVar = "Cooldown" } },
}
