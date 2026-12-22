-- Rengar, Savagery: the ready effects on his weapon and claw, 5 s (the stub's AutoBuffActivateEffect; see RengarQ.lua).
-- NOT RETAIL: written for Amberline. The attack itself is RengarQBuffBonusInternal's.
-- Riot's servers (15 replays of 1.0.0.151 and 152, 1 157 casts): the cast sets the cooldown to 0, the rank's cooldown runs from the hit
-- (879 of 882 plain casts) or from the end of this buff (35 casts, 5.0 to 5.3 s after), and Savagery is never cast again before that.
-- The empowered cast has no cooldown of its own (RengarQ.lua gives the basic one back).
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Level", RequiredVarTable = "InstanceVars" } },
  { Function = BBSealSpellSlot, Params = { State = true, SlotType = SpellSlots, SpellSlot = 0, TargetVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSealSpellSlot, Params = { State = false, SlotType = SpellSlots, SpellSlot = 0, TargetVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION } },
  { Function = BBIf, Params = { Src1Var = "Empowered", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Cooldown", SpellName = "RengarQ", DataField = "Cooldown", DataFieldByLevel = true,
        LevelVar = "Level", LevelVarTable = "InstanceVars" } },
    { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
    { Function = BBMath, Params = { Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "Cooldown", Src2Var = "Multiplier", Src1Value = 0, Src2Value = 0, DestVar = "Cooldown", MathOp = MO_MULTIPLY } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Cooldown", SlotNumber = 0, SlotType = SpellSlots,
        SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
  } },
}
