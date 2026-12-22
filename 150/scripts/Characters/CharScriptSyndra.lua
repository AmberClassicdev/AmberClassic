-- Syndra, as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Transcendent (the rank-5 bonuses) is applied inside each spell: Dark Sphere's 15 % more to champions, Force of Will's longer slow.
CharOnActivateBuildingBlocks = {
  -- The three spheres that orbit her (SyndraRVisual.lua).
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SyndraRVisual", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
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
-- Her line when Dark Sphere, Force of Will or Scatter the Weak reaches rank 5 (Transcendent): Riot sent the effect in the frame of the rank
-- (every rank-5 up of the 151 and 152 replays), on Syndra, target bone root. The 1.0.0.150 stub preloads the three names.
CharOnLevelUpSpellBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBIf, Params = { Src1Var = "Slot", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 0, DestVar = "Rank" } },
    { Function = BBIf, Params = { Src1Var = "Rank", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", TargetBoneName = "root", EffectName = "Syndra_Q5_dialogue.troy", Flags = 0, EffectIDVar = "LineFx",
          TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Slot", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "Rank" } },
    { Function = BBIf, Params = { Src1Var = "Rank", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", TargetBoneName = "root", EffectName = "Syndra_W5_dialogue.troy", Flags = 0, EffectIDVar = "LineFx",
          TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Slot", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "Rank" } },
    { Function = BBIf, Params = { Src1Var = "Rank", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      -- Riot's server named SyndraE5 into the slot in the frame of the rank, before the line (1.0.0.152 replay, 1322 s).
      { Function = BBSetSpell, Params = { SlotNumber = 2, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "SyndraE5", TargetVar = "Owner" } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", TargetBoneName = "root", EffectName = "Syndra_E5_dialogue.troy", Flags = 0, EffectIDVar = "LineFx",
          TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
          FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
    } },
  } },
}
-- Tooltip number (the 150 client fills it from the script; Riot's 1.0.0.150/151 replays, SpellTooltipVariables of Syndra's own spellbook):
-- Force of Will (@f2@) = how long it slows, SyndraW's Effect4 (1.5 s), a third longer at rank 5 (2.0 s), the figure SyndraWCast gives
-- SyndraWSlow. @f1@ is the cooldown line (Riot: 5.28 to 11.52 s, the rank's cooldown x (1 + cooldown stat); in the 1.0.0.150 data it is
-- SyndraWCast's, SyndraW's own is 0). Without this write the
-- client shows 0 seconds.
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "WLevelCd" } },
  { Function = BBIf, Params = { Src1Var = "WLevelCd", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "WCooldown", SpellName = "SyndraWCast", DataField = "Cooldown", DataFieldByLevel = true, LevelVar = "WLevelCd" } },
    { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
    { Function = BBMath, Params = { Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "WCooldown", Src2Var = "Multiplier", Src1Value = 0, Src2Value = 0, DestVar = "WCooldown", MathOp = MO_MULTIPLY } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "WCooldown", Index = 1, SlotNumber = 1, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "WLevel" } },
  { Function = BBIf, Params = { Src1Var = "WLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "WSlowTime", SpellName = "SyndraW", Effect = 4, LevelVar = "WLevel" } },
    { Function = BBIf, Params = { Src1Var = "WLevel", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "WSlowTime", Src1Value = 0, Src2Value = 1.3333333, DestVar = "WSlowTime", MathOp = MO_MULTIPLY } },
    } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "WSlowTime", Index = 2, SlotNumber = 1, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  } },
}
