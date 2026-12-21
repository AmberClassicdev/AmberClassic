-- Syndra, as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Transcendent (the rank-5 bonuses) is applied inside each spell: Dark Sphere's 15 % more to champions, Force of Will's longer slow.
CharOnActivateBuildingBlocks = {
  -- The three spheres that orbit her (SyndraRVisual.lua).
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SyndraRVisual", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SyndraPassive", BuffAddType = BUFF_RENEW_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "APBonusDamageToTowers",
      BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
      Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
      Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
-- Tooltip number (the 150 client fills it from the script; Riot's 1.0.0.150/151 replays, SpellTooltipVariables of Syndra's own spellbook):
-- Force of Will (@f2@) = how long it slows, SyndraW's Effect4 (1.5 s), a third longer at rank 5 (2.0 s), the figure SyndraWCast gives
-- SyndraWSlow. Riot's @f1@ (6.9 to 11.5, falling with the rank) is not drawn by the text and is not written. Without this write the
-- client shows 0 seconds.
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "WLevel" } },
  { Function = BBIf, Params = { Src1Var = "WLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "WSlowTime", SpellName = "SyndraW", Effect = 4, LevelVar = "WLevel" } },
    { Function = BBIf, Params = { Src1Var = "WLevel", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "WSlowTime", Src1Value = 0, Src2Value = 1.3333333, DestVar = "WSlowTime", MathOp = MO_MULTIPLY } },
    } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "WSlowTime", Index = 2, SlotNumber = 1, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  } },
}
