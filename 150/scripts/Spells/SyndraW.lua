-- Syndra, Force of Will (W), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- First cast: Syndra grabs a Dark Sphere or an enemy minion or monster near the target point and holds it for up to 5 s (SyndraW on
-- her; the slot becomes SyndraWCast). Second cast: she throws it at a point, dealing Effect2 + Coefficient * AP magic damage within
-- SyndraWCast's CastRadius and slowing by Effect1 % for Effect4 seconds (a third longer at rank 5, Transcendent). A thrown sphere lies
-- there for a fresh Effect2 seconds of Dark Sphere. The cooldown (SyndraWCast's) starts at the throw.
-- Reconstruction (RiotZed 4.17, MIT, content/kits/authored/syndra.lua): a click within 140 of a sphere or a minion picks it, else the
-- sphere nearest to Syndra within CastRange; the held object rides 150 units behind her; a grab with nothing to take costs nothing.
SelfExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Found", SrcValue = 0 } },
  { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "TargetPos", Range = 140,
      Flags = "AffectFriends AffectMinions AffectUntargetable ", IteratorVar = "Unit", MaximumUnitsToPick = 1, BuffNameFilter = "SyndraQSpell",
      InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Held", SrcVar = "Unit" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Found", SrcValue = 1 } },
  } },
  { Function = BBIf, Params = { Src1Var = "Found", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "TargetPos", Range = 140,
        Flags = "AffectEnemies AffectNeutral AffectMinions ", IteratorVar = "Unit", MaximumUnitsToPick = 1 }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Held", SrcVar = "Unit" } },
      { Function = BBSetVarInTable, Params = { DestVar = "Found", SrcValue = 2 } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Found", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Range", DataField = "CastRange" } },
    { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 0, RangeVar = "Range",
        Flags = "AffectFriends AffectMinions AffectUntargetable ", IteratorVar = "Unit", MaximumUnitsToPick = 1, BuffNameFilter = "SyndraQSpell",
        InclusiveBuffFilter = true }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Held", SrcVar = "Unit" } },
      { Function = BBSetVarInTable, Params = { DestVar = "Found", SrcValue = 1 } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Found", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Cost", DataField = "ManaCost", DataFieldByLevel = true, LevelVar = "Level" } },
    { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = 0, DeltaVar = "Cost", PARType = PAR_MANA } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SlotNumber = 1, SlotType = SpellSlots, SpellbookType = SPELLBOOK_CHAMPION,
        OwnerVar = "Owner", BroadcastEvent = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "SyndraHeld", DestVarTable = "CharVars", SrcVar = "Held" } },
    { Function = BBSetVarInTable, Params = { DestVar = "SyndraHeldKind", DestVarTable = "CharVars", SrcVar = "Found" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
    { Function = BBIf, Params = { Src1Var = "Found", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Held", AttackerVar = "Owner", BuffName = "SyndraWBuff", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Suppression, MaxStack = 1, NumberOfStacks = 1, Duration = 6, BuffVarsTable = "NextBuffVars",
          TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SyndraW", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 5, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
-- The hold, on Syndra: the slot is the throw, and the held object rides behind her.
OnBuffActivateBuildingBlocks = {
  { Function = BBSetSpell, Params = { SlotNumber = 1, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "SyndraWCast",
      TargetVar = "Owner" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SlotNumber = 1, SlotType = SpellSlots, SpellbookType = SPELLBOOK_CHAMPION,
      OwnerVar = "Owner", BroadcastEvent = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Thrown", DestVarTable = "CharVars", SrcValue = 0 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Held", SrcVar = "SyndraHeld", SrcVarTable = "CharVars" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 150, OffsetAngle = 180, PositionVar = "Ride" } },
  { Function = BBTeleportToPosition, Params = { OwnerVar = "Held", CastPositionName = "Ride" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetSpell, Params = { SlotNumber = 1, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "SyndraW",
      TargetVar = "Owner" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Held", SrcVar = "SyndraHeld", SrcVarTable = "CharVars" } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Held", AttackerVar = "Owner", BuffName = "SyndraWBuff" } },
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Cooldown", SpellName = "SyndraWCast", DataField = "Cooldown", DataFieldByLevel = true,
      LevelVar = "Level" } },
  { Function = BBGetStat, Params = { Stat = GetPercentCooldownMod, TargetVar = "Owner", DestVar = "CooldownStat" } },
  { Function = BBMath, Params = { Src2Var = "CooldownStat", Src1Value = 1, Src2Value = 0, DestVar = "Multiplier", MathOp = MO_ADD } },
  { Function = BBMath, Params = { Src1Var = "Cooldown", Src2Var = "Multiplier", Src1Value = 0, Src2Value = 0, DestVar = "Cooldown", MathOp = MO_MULTIPLY } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Cooldown", SlotNumber = 1, SlotType = SpellSlots,
      SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
}
