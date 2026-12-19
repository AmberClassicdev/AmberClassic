-- Varus, Hail of Arrows: the volley (see VarusE.lua). NOT RETAIL: written for Amberline. When it reaches its marker, the marker
-- carries the zone (VarusEZone) for Effect3 seconds.
BuffName = nil
SpellOnMissileEndBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Duration", SpellName = "VarusE", Effect = 3, LevelVar = "Level" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "VarusEZone", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Duration", BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
}
