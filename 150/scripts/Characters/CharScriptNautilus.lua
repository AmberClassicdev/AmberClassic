-- Nautilus, as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Staggering Blow (NautilusPassive): his basic attacks root their target, once per target every 12 s (NautilusPassiveCheck).
-- Depth Charge marks its target at the cast start (Riot's 151 replay 079770ba: NautilusGrandLineTarget, 1 s, and its two indicators in the
-- same frame as the cast, 3 casts of 3; the charge leaves 0.46 s later). The charge renews the mark for its whole run
-- (NautilusGrandLine.lua): Riot's indicators stayed until the eruption although its buff said 1 s.
CharOnSpellCastBuildingBlocks = {
  { Function = BBGetCastInfo, Params = { DestVar = "Slot", Info = GetSpellSlot } },
  { Function = BBIf, Params = { Src1Var = "Slot", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "NautilusGrandLineTarget",
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1,
        Duration = 1, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
CharOnActivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "NautilusPassive", BuffAddType = BUFF_RENEW_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "NautilusRunOverride", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "APBonusDamageToTowers",
      BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
      Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
      Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
-- Tooltip numbers (the 150 client fills them from the script; read off Riot's 1.0.0.151 replay of Nautilus, SpellTooltipVariables of his
-- own spellbook): Dredge Line @f1@ = the seconds a wall hit takes off its cooldown (the same product NautilusAnchorDragMissile subtracts:
-- the rank's cooldown x (1 + cooldown stat) x Effect3 %; Riot's series 8.1, 6.75, 5.85 ... follows the rank and the cooldown reduction),
-- Titan's Wrath @f1@ = 10 % of his bonus health (0.9735 at the start of the game and +0.97 per level, as the shield script reads it).
-- Without these writes the client shows +0 whatever Nautilus owns.
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBGetStat, Params = { Stat = GetFlatHPPoolMod, TargetVar = "Owner", DestVar = "BonusHealth" } },
  { Function = BBMath, Params = { Src1Var = "BonusHealth", Src1Value = 0, Src2Value = 0.1, MathOp = MO_MULTIPLY, DestVar = "WBonus" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "WBonus", Index = 1, SlotNumber = 1, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 0, DestVar = "QLevel" } },
  { Function = BBIf, Params = { Src1Var = "QLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "QCooldown", SpellName = "NautilusAnchorDrag", DataField = "Cooldown", DataFieldByLevel = true, LevelVar = "QLevel" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "QRefund", SpellName = "NautilusAnchorDrag", Effect = 3, LevelVar = "QLevel" } },
    { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
    { Function = BBMath, Params = { Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "QCooldown", Src2Var = "Multiplier", Src1Value = 0, Src2Value = 0, DestVar = "QSaved", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "QSaved", Src2Var = "QRefund", Src1Value = 0, Src2Value = 0, DestVar = "QSaved", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "QSaved", Src1Value = 0, Src2Value = 0.01, DestVar = "QSaved", MathOp = MO_MULTIPLY } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "QSaved", Index = 1, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  } },
}
